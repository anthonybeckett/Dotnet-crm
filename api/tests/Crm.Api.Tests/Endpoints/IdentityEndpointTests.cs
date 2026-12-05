using System.Net;
using System.Net.Http.Json;
using Crm.Api.Tests.Infrastructure;
using Crm.Modules.Identity.Application.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Crm.Api.Tests.Endpoints;

[Collection(ApiTestCollection.Name)]
public class IdentityEndpointTests(CrmApiFactory factory) : IAsyncLifetime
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
    public async Task Register_WithAdministratorAndValidCredentials_ReturnsOk()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync(IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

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
    public async Task Register_WithExistingEmail_ReturnsBadRequest()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync(IdentityRoles.Administrator);

        var existingUser = await factory.CreateUserAsync();

        await _client.LoginAsync(administrator);

        var request = new
        {
            existingUser.Email,
            existingUser.Password
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkAndAuthenticatesUser()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        await _client.RefreshAntiforgeryTokenAsync();

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/identity/login?useCookies=true",
            new
            {
                user.Email,
                user.Password
            });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(
            "Crm.Auth=",
            StringComparison.Ordinal));

        await _client.RefreshAntiforgeryTokenAsync();

        var accountResponse = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        var account = await accountResponse.Content.ReadFromJsonAsync<IdentityInfoResponse>();

        Assert.NotNull(account);
        Assert.Equal(user.Email, account.Email);
        Assert.False(account.IsEmailConfirmed);
    }

    [Fact]
    public async Task Login_WithIncorrectPassword_ReturnsUnauthorized()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        await _client.RefreshAntiforgeryTokenAsync();

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/login?useCookies=true", new
        {
            user.Email,
            Password = "IncorrectPassword123!"
        });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAccountInfo_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/identity/manage/info");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithAuthenticatedUser_ReturnsNoContentAndSignsOut()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        await _client.LoginAsync(user);

        var accountResponse = await _client.GetAsync( "/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        // Act
        var response = await _client.PostAsync( "/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await _client.RefreshAntiforgeryTokenAsync();

        var signedOutResponse = await _client.GetAsync( "/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.Unauthorized, signedOutResponse.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.PostAsync("/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    [Fact]
    public async Task Register_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync( "/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    [Fact]
    public async Task Register_WithNonAdministrator_ReturnsForbidden()
    {
        // Arrange
        var user = await factory.CreateUserAsync();

        await _client.LoginAsync(user);

        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync( "/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();

        return Task.CompletedTask;
    }

    private record IdentityInfoResponse(string Email, bool IsEmailConfirmed);
}