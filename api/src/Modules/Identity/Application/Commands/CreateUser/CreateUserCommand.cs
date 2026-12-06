namespace Crm.Modules.Identity.Application.Commands.CreateUser;

public sealed class CreateUserCommand(string email, string password, string role)
{
    public string Email { get; } = email;

    public string Password { get; } = password;

    public string Role { get; } = role;
}