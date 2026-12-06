using System.Net;
using System.Net.Http.Json;
using Crm.Api.Tests.Infrastructure;
using Crm.Modules.Identity.Application.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Crm.Api.Tests.Endpoints;

[Collection(ApiTestCollection.Name)]
public class AntiforgeryEndpointTests(CrmApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    public Task InitializeAsync()
    {
        return factory.ResetDatabaseAsync();
    }

    [Fact]
    public async Task Login_WithoutAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/login?useCookies=true", new
        {
            user.Email,
            user.Password
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    [Fact]
    public async Task CreateUser_WithInvalidAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync(IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        _client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", "invalid-token");

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!",
            Role = IdentityRoles.User
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    [Fact]
    public async Task CreateUser_WithValidAntiforgeryToken_ReturnsCreated()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync(IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!",
            Role = IdentityRoles.User
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithAnonymousAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        await _client.RefreshAntiforgeryTokenAsync();

        var loginResponse = await _client.PostAsJsonAsync("/api/identity/login?useCookies=true", new
        {
            user.Email,
            user.Password
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var accountResponse = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        // Act
        var response = await _client.PostAsync("/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);

        var authenticatedResponse = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, authenticatedResponse.StatusCode);
    }

    [Fact]
    public async Task CreateUser_WithMissingAntiforgeryHeader_ReturnsBadRequest()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync(IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!",
            Role = IdentityRoles.User
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    [Fact]
    public async Task Login_WithMissingAntiforgeryCookie_ReturnsBadRequest()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        await _client.RefreshAntiforgeryTokenAsync();

        var token = _client.DefaultRequestHeaders
            .GetValues("X-XSRF-TOKEN")
            .Single();

        using var clientWithoutCookies = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });

        clientWithoutCookies.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);

        // Act
        var response = await clientWithoutCookies.PostAsJsonAsync("/api/identity/login?useCookies=true", new
        {
            user.Email,
            user.Password
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    [Fact]
    public async Task Login_WithAuthenticatedAntiforgeryTokenAfterLogout_ReturnsBadRequest()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        await _client.LoginAsync(user);

        var logoutResponse = await _client.PostAsync("/api/identity/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var accountResponse = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.Unauthorized, accountResponse.StatusCode);

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/login?useCookies=true", new
        {
            user.Email,
            user.Password
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();

        return Task.CompletedTask;
    }
}