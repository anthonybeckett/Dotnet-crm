using Crm.Modules.Customers.Infrastructure.Persistence;
using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Infrastructure.Entities;
using Crm.Modules.Identity.Infrastructure.Persistence;
using Crm.Modules.Identity.Infrastructure.Provisioning;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Respawn;
using Respawn.Graph;

namespace Crm.Api.Tests.Infrastructure;

public class CrmApiFactory : WebApplicationFactory<Program>
{
    private string? _testConnectionString;

    private Respawner? _respawner;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var testConfiguration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .Build();

        var testConnectionString = testConfiguration.GetConnectionString("CrmTestDb") ??
                                   throw new InvalidOperationException(
                                       "CrmTestDb connection string was not found in User Secrets.");

        EnsureTestDatabase(testConnectionString);

        builder.UseSetting("ConnectionStrings:CrmDb", testConnectionString);
        builder.UseEnvironment("Testing");
        
        builder.UseSetting("Identity:Administrator:Email", string.Empty);
        builder.UseSetting("Identity:Administrator:Password", string.Empty);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<CustomersDbContext>();
        var identityDbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        _testConnectionString = dbContext.Database.GetConnectionString()
                                ?? throw new InvalidOperationException(
                                    "The effective test connection string was not found.");

        EnsureTestDatabase(_testConnectionString);

        var identityConnectionString = identityDbContext.Database.GetConnectionString()
                                       ?? throw new InvalidOperationException(
                                           "The Identity connection string was not found.");

        EnsureTestDatabase(identityConnectionString);

        dbContext.Database.Migrate();
        identityDbContext.Database.Migrate();

        return host;
    }

    public async Task ResetDatabaseAsync()
    {
        _ = Services;

        var connectionString = _testConnectionString ??
                               throw new InvalidOperationException("The test database has not been initialised.");

        EnsureTestDatabase(connectionString);

        await using var connection = new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        if (connection.Database != "crm_test")
        {
            throw new InvalidOperationException("Refusing to reset a non-test database.");
        }

        _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,

            SchemasToInclude =
            [
                "customers",
                "identity"
            ],

            TablesToIgnore =
            [
                new Table("identity", "__EFMigrationsHistory"),
                new Table("customers", "__EFMigrationsHistory")
            ]
        });

        await _respawner.ResetAsync(connection);
        
        await using var scope = Services.CreateAsyncScope();

        var provisioner = scope.ServiceProvider.GetRequiredService<IdentityProvisioner>();

        await provisioner.ProvisionRolesAsync();
    }
    
    public async Task<TestUser> CreateUserAsync(string role = IdentityRoles.User)
    {
        await using var scope = Services.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var email = $"{Guid.NewGuid()}@example.com";
        const string password = "CrmTestPassword123!";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email
        };

        var createResult = await userManager.CreateAsync(user, password);

        EnsureIdentitySucceeded(createResult);

        var roleResult = await userManager.AddToRoleAsync(user, role);

        EnsureIdentitySucceeded(roleResult);

        return new TestUser(user.Id, email, password);
    }

    private static void EnsureTestDatabase(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);

        if (builder.Database != "crm_test")
        {
            throw new InvalidOperationException("Integration tests must only run against the crm_test database.");
        }
    }
    
    private static void EnsureIdentitySucceeded(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));

        throw new InvalidOperationException($"Failed to provision test identity: {errors}");
    }
}