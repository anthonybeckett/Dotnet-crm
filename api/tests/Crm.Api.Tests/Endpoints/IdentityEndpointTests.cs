using System.Net;
using System.Net.Http.Json;
using Crm.Api.Tests.Infrastructure;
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
    public async Task Register_WithValidCredentials_ReturnsOk()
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
    public async Task Register_WithExistingEmail_ReturnsBadRequest()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        var firstResponse = await _client.PostAsJsonAsync("/api/identity/register", request);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkAndAuthenticatesUser()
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

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/login?useCookies=true", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Set-Cookie"));
        
        await _client.RefreshAntiforgeryTokenAsync();

        var accountResponse = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        var account = await accountResponse.Content.ReadFromJsonAsync<IdentityInfoResponse>();

        Assert.NotNull(account);
        Assert.Equal(request.Email, account.Email);
        Assert.False(account.IsEmailConfirmed);
    }

    [Fact]
    public async Task Login_WithIncorrectPassword_ReturnsUnauthorized()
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

        var loginRequest = new
        {
            request.Email,
            Password = "IncorrectPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/identity/login?useCookies=true", loginRequest);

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
        
        await _client.RefreshAntiforgeryTokenAsync();

        var accountResponse = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        // Act
        var response = await _client.PostAsync("/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        
        await _client.RefreshAntiforgeryTokenAsync();

        var accountResponseAfterLogout = await _client.GetAsync("/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.Unauthorized, accountResponseAfterLogout.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.PostAsync("/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    public Task DisposeAsync()
    {
        _client.Dispose();

        return Task.CompletedTask;
    }

    private record IdentityInfoResponse(string Email, bool IsEmailConfirmed);
}