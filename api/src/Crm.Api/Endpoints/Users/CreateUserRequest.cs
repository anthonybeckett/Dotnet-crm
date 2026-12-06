namespace Crm.Api.Endpoints.Users;

public sealed class CreateUserRequest
{
    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;
}