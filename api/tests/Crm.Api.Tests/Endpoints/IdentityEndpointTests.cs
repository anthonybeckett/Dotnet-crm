using System.Net;
using System.Net.Http.Json;
using Crm.Api.Tests.Infrastructure;

namespace Crm.Api.Tests.Endpoints;

public class IdentityEndpointTests(CrmApiFactory factory) : IClassFixture<CrmApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_WithValidCredentials_ReturnsOk()
    {
        // Arrange
        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync( "/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsBadRequest()
    {
        // Arrange
        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        var firstResponse = await _client.PostAsJsonAsync( "/api/identity/register", request);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Act
        var response = await _client.PostAsJsonAsync( "/api/identity/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    
    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkAndAuthenticatesUser()
    {
        // Arrange
        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        var registerResponse = await _client.PostAsJsonAsync( "/api/identity/register", request);

        registerResponse.EnsureSuccessStatusCode();

        // Act
        var response = await _client.PostAsJsonAsync( "/api/identity/login?useCookies=true", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Set-Cookie"));

        var accountResponse = await _client.GetAsync( "/api/identity/manage/info");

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
        var request = new
        {
            Email = $"{Guid.NewGuid()}@example.com",
            Password = "CrmTestPassword123!"
        };

        var registerResponse = await _client.PostAsJsonAsync( "/api/identity/register", request);

        registerResponse.EnsureSuccessStatusCode();

        var loginResponse = await _client.PostAsJsonAsync( "/api/identity/login?useCookies=true", request);

        loginResponse.EnsureSuccessStatusCode();

        var accountResponse = await _client.GetAsync( "/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);

        // Act
        var response = await _client.PostAsync( "/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var accountResponseAfterLogout = await _client.GetAsync( "/api/identity/manage/info");

        Assert.Equal(HttpStatusCode.Unauthorized, accountResponseAfterLogout.StatusCode);
    }
    
    [Fact]
    public async Task Logout_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.PostAsync( "/api/identity/logout", null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    private record IdentityInfoResponse(string Email, bool IsEmailConfirmed);
}