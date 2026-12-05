using System.Net;
using System.Net.Http.Json;
using Crm.Api.Tests.Infrastructure;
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
    public async Task Register_WithoutAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    [Fact]
    public async Task Register_WithInvalidAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        _client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", "invalid-token");

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    [Fact]
    public async Task Register_WithValidAntiforgeryToken_ReturnsOk()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithAnonymousAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        var registerResponse = await _client.PostAsJsonAsync("/api/identity/register", request);

        registerResponse.EnsureSuccessStatusCode();

        var loginResponse = await _client.PostAsJsonAsync("/api/identity/login?useCookies=true", request);

        loginResponse.EnsureSuccessStatusCode();

        var accountResponse = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        // Act
        var response = await _client.PostAsync("/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);

        var accountResponseAfterLogout = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponseAfterLogout.StatusCode);
    }

    [Fact]
    public async Task Register_WithMissingAntiforgeryHeader_ReturnsBadRequest()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }

    [Fact]
    public async Task Register_WithMissingAntiforgeryCookie_ReturnsBadRequest()
    {
        // Arrange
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

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await clientWithoutCookies.PostAsJsonAsync("/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }
    
    [Fact]
    public async Task Register_WithAuthenticatedAntiforgeryTokenAfterLogout_ReturnsBadRequest()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        var registerResponse = await _client.PostAsJsonAsync( "/api/identity/register", request);

        registerResponse.EnsureSuccessStatusCode();

        var loginResponse = await _client.PostAsJsonAsync( "/api/identity/login?useCookies=true", request);

        loginResponse.EnsureSuccessStatusCode();

        await _client.RefreshAntiforgeryTokenAsync();

        var logoutResponse = await _client.PostAsync( "/api/identity/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var accountResponse = await _client.GetAsync( "/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.Unauthorized, accountResponse.StatusCode);

        var newRequest = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync( "/api/identity/register", newRequest);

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