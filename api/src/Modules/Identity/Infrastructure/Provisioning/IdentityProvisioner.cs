using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Infrastructure.Entities;
using Crm.Modules.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Crm.Modules.Identity.Infrastructure.Provisioning;

public class IdentityProvisioner(
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<AdministratorOptions> administratorOptions,
    IdentityDbContext dbContext
)
{
    public async Task ProvisionRolesAsync()
    {
        string[] roles =
        [
            IdentityRoles.Administrator,
            IdentityRoles.User
        ];

        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));

            EnsureSucceeded(result, $"create role '{role}'");
        }
    }

    public async Task ProvisionAdministratorAsync()
    {
        var options = administratorOptions.Value;

        if (string.IsNullOrWhiteSpace(options.Email) && string.IsNullOrWhiteSpace(options.Password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            throw new InvalidOperationException("Both administrator email and password must be configured.");
        }

        var existingUser = await userManager.FindByEmailAsync(options.Email);

        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, IdentityRoles.Administrator))
            {
                throw new InvalidOperationException("The configured administrator account already exists but does not have the Administrator role.");
            }

            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var administrator = new ApplicationUser
        {
            UserName = options.Email,
            Email = options.Email
        };

        var createResult = await userManager.CreateAsync(administrator, options.Password);

        EnsureSucceeded(createResult, "create administrator");

        var roleResult = await userManager.AddToRoleAsync(administrator, IdentityRoles.Administrator);

        EnsureSucceeded(roleResult, "assign Administrator role");

        await transaction.CommitAsync();
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));

        throw new InvalidOperationException($"Failed to {operation}: {errors}");
    }
}