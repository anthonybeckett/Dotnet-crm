using System.Net;
using System.Net.Http.Json;
using Crm.Api.Tests.Infrastructure;
using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Application.Models;
using Crm.Modules.Identity.Infrastructure.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Api.Tests.Endpoints;

[Collection(ApiTestCollection.Name)]
public class UserEndpointTests(CrmApiFactory factory) : IAsyncLifetime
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

    [Theory]
    [InlineData(IdentityRoles.User)]
    [InlineData(IdentityRoles.Administrator)]
    public async Task CreateUser_WithValidRequest_ReturnsCreated(
        string role)
    {
        // Arrange
        var administrator = await factory.CreateUserAsync(IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        const string email = "employee@example.com";
        const string password = "CrmTestPassword123!";

        var request = new
        {
            Email = email,
            Password = password,
            Role = role
        };

        // Act
        using var response = await _client.PostAsJsonAsync("/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await response.Content
            .ReadFromJsonAsync<UserDto>();

        Assert.NotNull(user);
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(email, user.Email);
        Assert.False(user.IsEmailConfirmed);
        Assert.Single(user.Roles);
        Assert.Contains(role, user.Roles);

        Assert.Equal($"/api/users/{user.Id}", response.Headers.Location?.OriginalString);

        // Verify the persisted account
        await using var scope = factory.Services.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var persistedUser = await userManager.FindByIdAsync(user.Id.ToString());

        Assert.NotNull(persistedUser);
        Assert.Equal(email, persistedUser.Email);

        Assert.True(await userManager.IsInRoleAsync(persistedUser, role));

        Assert.True(await userManager.CheckPasswordAsync(persistedUser, password));
    }

    [Fact]
    public async Task CreateUser_WithValidRequest_NewUserCanLogin()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync(IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        const string email = "employee@example.com";
        const string password = "CrmTestPassword123!";

        var request = new
        {
            Email = email,
            Password = password,
            Role = IdentityRoles.User
        };

        using var createResponse = await _client.PostAsJsonAsync("/api/users", request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var user = await createResponse.Content.ReadFromJsonAsync<UserDto>();

        Assert.NotNull(user);

        using var userClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var testUser = new TestUser(user.Id, email, password);

        // Act
        await userClient.LoginAsync(testUser);

        using var response = await userClient.GetAsync( "/api/identity/manage/info");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var accountInfo = await response.Content.ReadFromJsonAsync<IdentityInfoResponse>();

        Assert.NotNull(accountInfo);
        Assert.Equal(email, accountInfo.Email);
        Assert.False(accountInfo.IsEmailConfirmed);
    }
    
    [Fact]
    public async Task CreateUser_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        var request = new
        {
            Email = "employee@example.com",
            Password = "CrmTestPassword123!",
            Role = IdentityRoles.User
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    [Theory]
    [InlineData(IdentityRoles.User)]
    [InlineData(IdentityRoles.Administrator)]
    public async Task CreateUser_WithNonAdministrator_ReturnsForbidden(
        string role)
    {
        // Arrange
        var existingUser = await factory.CreateUserAsync( IdentityRoles.User);

        await _client.LoginAsync(existingUser);

        var request = new
        {
            Email = "employee@example.com",
            Password = "CrmTestPassword123!",
            Role = role
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var persistedUser = await userManager.FindByEmailAsync(request.Email);

        Assert.Null(persistedUser);
    }
    
    [Fact]
    public async Task CreateUser_WithoutAntiforgeryHeader_ReturnsBadRequest()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync( IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        var request = new
        {
            Email = "employee@example.com",
            Password = "CrmTestPassword123!",
            Role = IdentityRoles.User
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }
    
    [Fact]
    public async Task CreateUser_WithInvalidAntiforgeryToken_ReturnsBadRequest()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync( IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        _client.DefaultRequestHeaders.Add( "X-XSRF-TOKEN", "invalid-token");

        var request = new
        {
            Email = "employee@example.com",
            Password = "CrmTestPassword123!",
            Role = IdentityRoles.User
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Antiforgery validation failed.", content);
    }
    
    [Theory]
    [InlineData("", "CrmTestPassword123!", IdentityRoles.User, "Email")]
    [InlineData("invalid-email", "CrmTestPassword123!", IdentityRoles.User, "Email")]
    [InlineData("employee@example.com", "", IdentityRoles.User, "Password")]
    [InlineData("employee@example.com", "CrmTestPassword123!", "Manager", "Role")]
    public async Task CreateUser_WithInvalidRequest_ReturnsBadRequest(
        string email,
        string password,
        string role,
        string expectedProperty)
    {
        // Arrange
        var administrator = await factory.CreateUserAsync( IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        var request = new
        {
            Email = email,
            Password = password,
            Role = role
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemDetails);

        Assert.Equal("One or more validation errors occurred.", problemDetails.Title);

        Assert.Contains(expectedProperty, problemDetails.Errors.Keys);
    }
    
    [Fact]
    public async Task CreateUser_WithWeakPassword_ReturnsBadRequest()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync( IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        var request = new
        {
            Email = "employee@example.com",
            Password = "weak",
            Role = IdentityRoles.User
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content
            .ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problemDetails);
        Assert.Equal("User creation failed.", problemDetails.Title);
        Assert.True(problemDetails.Extensions.ContainsKey("errors"));

        // Verify no account was persisted
        await using var scope = factory.Services.CreateAsyncScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var persistedUser = await userManager.FindByEmailAsync(request.Email);

        Assert.Null(persistedUser);
    }
    
    [Fact]
    public async Task CreateUser_WithExistingEmail_ReturnsConflict()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync( IdentityRoles.Administrator);

        var existingUser = await factory.CreateUserAsync( IdentityRoles.User);

        await _client.LoginAsync(administrator);

        var request = new
        {
            Email = existingUser.Email,
            Password = "DifferentPassword123!",
            Role = IdentityRoles.Administrator
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var problemDetails = await response.Content
            .ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problemDetails);
        Assert.Equal("User creation failed.", problemDetails.Title);
        Assert.True(problemDetails.Extensions.ContainsKey("errors"));

        // Verify the existing account remains unchanged
        await using var scope = factory.Services.CreateAsyncScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var persistedUser = await userManager.FindByEmailAsync(existingUser.Email);

        Assert.NotNull(persistedUser);
        Assert.Equal(existingUser.Id, persistedUser.Id);
        Assert.True(await userManager.IsInRoleAsync(persistedUser, IdentityRoles.User));
        Assert.False(await userManager.IsInRoleAsync(persistedUser, IdentityRoles.Administrator));
        Assert.True(await userManager.CheckPasswordAsync(persistedUser, existingUser.Password));
    }
    
    [Fact]
    public async Task CreateUser_WhenRoleDoesNotExist_RollsBackUserCreation()
    {
        // Arrange
        var administrator = await factory.CreateUserAsync( IdentityRoles.Administrator);

        await _client.LoginAsync(administrator);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            var role = await roleManager.FindByNameAsync(IdentityRoles.User);

            Assert.NotNull(role);

            var deleteResult = await roleManager.DeleteAsync(role);

            Assert.True(deleteResult.Succeeded);
        }

        var request = new
        {
            Email = "employee@example.com",
            Password = "CrmTestPassword123!",
            Role = IdentityRoles.User
        };

        // Act
        using var response = await _client.PostAsJsonAsync( "/api/users", request);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        await using var verificationScope = factory.Services.CreateAsyncScope();

        var userManager = verificationScope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var persistedUser = await userManager.FindByEmailAsync(request.Email);

        Assert.Null(persistedUser);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();

        return Task.CompletedTask;
    }
    
    private sealed record IdentityInfoResponse(string Email, bool IsEmailConfirmed);
}