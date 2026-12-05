using System.Net;
using System.Net.Http.Json;
using Crm.Api.Tests.Infrastructure;
using Crm.Api.Contracts.Customers;
using Crm.Modules.Customers.Domain.Enums;
using Crm.Shared.Pagination;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Crm.Api.Tests.Endpoints;

[Collection(ApiTestCollection.Name)]
public class CustomerEndpointTests(CrmApiFactory factory) : IAsyncLifetime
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
    public async Task CreateCustomer_WithValidRequest_ReturnsCreated()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var request = new
        {
            CustomerType = 1,
            Name = "Integration Test Customer",
            Email = "integration@example.com",
            PhoneNumber = "07700900123"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/customers/", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdCustomer = await response.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        Assert.NotNull(createdCustomer);
        Assert.NotEqual(Guid.Empty, createdCustomer.Id);

        var getResponse = await _client.GetAsync($"/api/customers/{createdCustomer.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var customer = await getResponse.Content
            .ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(customer);
        Assert.Equal("Integration Test Customer", customer.Name);
        Assert.Equal("integration@example.com", customer.Email);
        Assert.Equal("07700900123", customer.PhoneNumber);
        Assert.Equal(1, (int)customer.CustomerType);
    }

    [Fact]
    public async Task GetCustomers_ReturnsPagedResult()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();

        var firstCustomer = new
        {
            CustomerType = 1,
            Name = "John Smith",
            Email = "john@example.com",
            PhoneNumber = "07700900123"
        };

        var secondCustomer = new
        {
            CustomerType = 2,
            Name = "Acme Limited",
            Email = "contact@acme.example.com",
            PhoneNumber = "01234567890"
        };

        var firstResponse = await _client.PostAsJsonAsync( "/api/customers/", firstCustomer);

        firstResponse.EnsureSuccessStatusCode();

        var secondResponse = await _client.PostAsJsonAsync( "/api/customers/", secondCustomer);

        secondResponse.EnsureSuccessStatusCode();

        // Act
        var response = await _client.GetAsync( "/api/customers/?page=1&pageSize=20");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<PagedResult<CustomerResponse>>();

        Assert.NotNull(result);
        Assert.Equal(1, result.Page);
        Assert.Equal(20, result.PageSize);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);

        Assert.Equal("Acme Limited", result.Items[0].Name);
        Assert.Equal("John Smith", result.Items[1].Name);
    }

    [Fact]
    public async Task CreateCustomer_WithInvalidRequest_ReturnsBadRequest()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var request = new
        {
            CustomerType = 1,
            Name = "",
            Email = "invalid-email",
            PhoneNumber = "07700900123"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/customers/", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCustomerById_WithUnknownId_ReturnsNotFound()
    {
        // Arrange
        var unknownId = Guid.CreateVersion7();

        // Act
        var response = await _client.GetAsync($"/api/customers/{unknownId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCustomer_WithValidDetails_ReturnsNoContent()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "John Smith",
            "john.smith@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        var updateRequest = new UpdateCustomerRequest(
            CustomerType.Organisation,
            "John Smith Updated",
            "john.updated@example.com",
            "0987654321");

        // Act
        var updateResponse = await _client.PutAsJsonAsync($"/api/customers/{createdCustomer!.Id}", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/customers/{createdCustomer.Id}");

        getResponse.EnsureSuccessStatusCode();

        var updatedCustomer = await getResponse.Content.ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(updatedCustomer);
        Assert.Equal("John Smith Updated", updatedCustomer.Name);
        Assert.Equal(CustomerType.Organisation, updatedCustomer.CustomerType);
        Assert.Equal("john.updated@example.com", updatedCustomer.Email);
        Assert.Equal("0987654321", updatedCustomer.PhoneNumber);
    }

    [Fact]
    public async Task UpdateCustomer_WithUnknownId_ReturnsNotFound()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var customerId = Guid.NewGuid();

        var updateRequest = new UpdateCustomerRequest(
            CustomerType.Individual,
            "John Smith",
            "john.smith@example.com",
            "0123456789");

        // Act
        var response = await _client.PutAsJsonAsync($"/api/customers/{customerId}", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ArchiveCustomer_WithExistingId_ReturnsNoContent()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Archive Test Customer",
            "archive@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        // Act
        var archiveResponse = await _client.DeleteAsync($"/api/customers/{createdCustomer!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/customers/{createdCustomer.Id}");

        getResponse.EnsureSuccessStatusCode();

        var archivedCustomer = await getResponse.Content.ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(archivedCustomer);
        Assert.True(archivedCustomer.IsArchived);
    }

    [Fact]
    public async Task ArchiveCustomer_WithUnknownId_ReturnsNotFound()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var customerId = Guid.NewGuid();

        // Act
        var response = await _client.DeleteAsync(
            $"/api/customers/{customerId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCustomers_AfterArchivingCustomer_ExcludesArchivedCustomer()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Customer To Archive",
            "archive-list@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        await _client.DeleteAsync($"/api/customers/{createdCustomer!.Id}");

        // Act
        var response = await _client.GetAsync("/api/customers/?page=1&pageSize=100");

        response.EnsureSuccessStatusCode();

        var customers = await response.Content.ReadFromJsonAsync<PagedResult<CustomerResponse>>();

        // Assert
        Assert.NotNull(customers);
        Assert.DoesNotContain(customers.Items, customer => customer.Id == createdCustomer.Id);
    }

    [Fact]
    public async Task UpdateCustomer_WithArchivedCustomer_ReturnsConflict()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Archived Customer",
            "archived@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        await _client.DeleteAsync($"/api/customers/{createdCustomer!.Id}");

        var updateRequest = new UpdateCustomerRequest(
            CustomerType.Individual,
            "Updated Archived Customer",
            "updated@example.com",
            "0987654321");

        // Act
        var response = await _client.PutAsJsonAsync($"/api/customers/{createdCustomer.Id}", updateRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ArchiveCustomer_WithAlreadyArchivedCustomer_ReturnsConflict()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Already Archived Customer",
            "already.archived@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        // First archive should succeed
        var firstArchiveResponse = await _client.DeleteAsync($"/api/customers/{createdCustomer!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, firstArchiveResponse.StatusCode);

        // Act – attempt to archive again
        var secondArchiveResponse = await _client.DeleteAsync($"/api/customers/{createdCustomer.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, secondArchiveResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomers_WithIncludeArchivedTrue_IncludesArchivedCustomer()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Archived Customer Included",
            "archived.included@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        var archiveResponse = await _client.DeleteAsync($"/api/customers/{createdCustomer!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        // Act
        var response = await _client.GetAsync("/api/customers/?page=1&pageSize=100&includeArchived=true");

        response.EnsureSuccessStatusCode();

        var customers = await response.Content.ReadFromJsonAsync<PagedResult<CustomerResponse>>();

        // Assert
        Assert.NotNull(customers);

        var archivedCustomer = Assert.Single(customers.Items, customer => customer.Id == createdCustomer.Id);

        Assert.True(archivedCustomer.IsArchived);
    }

    [Fact]
    public async Task GetCustomers_WithIncludeArchivedFalse_ExcludesArchivedCustomer()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Archived Customer Excluded",
            "archived.excluded@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        var archiveResponse = await _client.DeleteAsync($"/api/customers/{createdCustomer!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        // Act
        var response = await _client.GetAsync("/api/customers/?page=1&pageSize=100&includeArchived=false");

        response.EnsureSuccessStatusCode();

        var customers = await response.Content.ReadFromJsonAsync<PagedResult<CustomerResponse>>();

        // Assert
        Assert.NotNull(customers);

        Assert.DoesNotContain(customers.Items, customer => customer.Id == createdCustomer.Id);
    }

    [Fact]
    public async Task RestoreCustomer_WithArchivedCustomer_ReturnsNoContent()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Customer To Restore",
            "restore@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        var archiveResponse = await _client.DeleteAsync($"/api/customers/{createdCustomer!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        // Act
        var restoreResponse = await _client.PostAsync($"/api/customers/{createdCustomer.Id}/restore", null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, restoreResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/customers/{createdCustomer.Id}");

        getResponse.EnsureSuccessStatusCode();

        var restoredCustomer = await getResponse.Content.ReadFromJsonAsync<CustomerResponse>();

        Assert.NotNull(restoredCustomer);
        Assert.False(restoredCustomer.IsArchived);
    }

    [Fact]
    public async Task RestoreCustomer_WithActiveCustomer_ReturnsConflict()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var createRequest = new CreateCustomerRequest(
            CustomerType.Individual,
            "Active Customer",
            "active@example.com",
            "0123456789");

        var createResponse = await _client.PostAsJsonAsync("/api/customers/", createRequest);

        createResponse.EnsureSuccessStatusCode();

        var createdCustomer = await createResponse.Content.ReadFromJsonAsync<CustomerCreatedResponse>();

        // Act
        var response = await _client.PostAsync($"/api/customers/{createdCustomer!.Id}/restore", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task RestoreCustomer_WithUnknownId_ReturnsNotFound()
    {
        // Arrange
        await _client.RefreshAntiforgeryTokenAsync();
        
        var customerId = Guid.CreateVersion7();

        // Act
        var response = await _client.PostAsync($"/api/customers/{customerId}/restore", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    
    public Task DisposeAsync()
    {
        _client.Dispose();

        return Task.CompletedTask;
    }

    private record CustomerCreatedResponse(Guid Id);
}