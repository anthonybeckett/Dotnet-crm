namespace Crm.Modules.Identity.Application.Models;

public sealed record UserDto(Guid Id, string Email, bool IsEmailConfirmed, IReadOnlyCollection<string> Roles);