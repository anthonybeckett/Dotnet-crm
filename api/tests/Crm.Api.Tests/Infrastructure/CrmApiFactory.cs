using Crm.Modules.Customers.Infrastructure.Persistence;
using Crm.Modules.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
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
    }

    private static void EnsureTestDatabase(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);

        if (builder.Database != "crm_test")
        {
            throw new InvalidOperationException("Integration tests must only run against the crm_test database.");
        }
    }
}