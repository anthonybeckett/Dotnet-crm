using Crm.Modules.Identity.Application.Abstractions.Services;
using Crm.Modules.Identity.Application.Models;
using FluentValidation;

namespace Crm.Modules.Identity.Application.Commands.CreateUser;

public sealed class CreateUserCommandExecutor(IUserManagementService userManagementService, IValidator<CreateUserCommand> validator)
{
    public async Task<UserDto> ExecuteAsync(CreateUserCommand command, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        return await userManagementService.CreateUserAsync(
            command.Email,
            command.Password,
            command.Role,
            cancellationToken);
    }
}