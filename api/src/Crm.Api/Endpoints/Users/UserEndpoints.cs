using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Application.Commands.CreateUser;

namespace Crm.Api.Endpoints.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(IdentityPolicies.ManageUsers);

        group.MapPost("/", CreateUserAsync).WithName("CreateUser");

        return app;
    }

    private static async Task<IResult> CreateUserAsync(
        CreateUserRequest request,
        CreateUserCommandExecutor executor,
        CancellationToken cancellationToken)
    {
        var command = new CreateUserCommand(
            request.Email,
            request.Password,
            request.Role);

        var user = await executor.ExecuteAsync(command, cancellationToken);

        return Results.Created( $"/api/users/{user.Id}", user);
    }
}