using Crm.Modules.Identity.Application.Abstractions.Services;
using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Application.Exceptions;
using Crm.Modules.Identity.Application.Models;
using Crm.Modules.Identity.Infrastructure.Entities;
using Crm.Modules.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Crm.Modules.Identity.Infrastructure.Services;

public sealed class UserManagementService(UserManager<ApplicationUser> userManager, IdentityDbContext dbContext)
    : IUserManagementService
{
    public async Task<UserDto> CreateUserAsync(
        string email,
        string password,
        string role,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (role is not (IdentityRoles.Administrator or IdentityRoles.User))
        {
            throw new UserCreationException(["The specified role is not supported."]);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email
        };

        var createResult = await userManager.CreateAsync(user, password);

        EnsureSucceeded(createResult);

        cancellationToken.ThrowIfCancellationRequested();

        IdentityResult roleResult;

        try
        {
            roleResult = await userManager.AddToRoleAsync(user, role);
        }
        catch (InvalidOperationException exception)
        {
            throw new Exception("Failed to assign the requested role to the user.", exception);
        }

        if (!roleResult.Succeeded)
        {
            throw new Exception("Failed to assign the requested role to the user.");
        }

        await transaction.CommitAsync(cancellationToken);

        return new UserDto(user.Id, email, user.EmailConfirmed, [role]);
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = result.Errors.ToArray();

        var isConflict = errors.Any(error => error.Code is
            nameof(IdentityErrorDescriber.DuplicateEmail) or
            nameof(IdentityErrorDescriber.DuplicateUserName));

        var reason = isConflict
            ? UserCreationFailureReason.Conflict
            : UserCreationFailureReason.Validation;

        throw new UserCreationException(errors.Select(error => error.Description).ToArray(), reason);
    }
}