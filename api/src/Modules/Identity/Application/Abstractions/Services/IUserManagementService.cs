using Crm.Modules.Identity.Application.Models;

namespace Crm.Modules.Identity.Application.Abstractions.Services;

public interface IUserManagementService
{
    Task<UserDto> CreateUserAsync(string email, string password, string role, CancellationToken cancellationToken);
}