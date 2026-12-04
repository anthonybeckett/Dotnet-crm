using Crm.Modules.Identity.Infrastructure.Entities;
using Microsoft.AspNetCore.Identity;

namespace Crm.Api.Endpoints.Identity;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var identity = app.MapGroup("/api/identity").WithTags("Identity");

        identity.MapIdentityApi<ApplicationUser>();

        identity.MapPost("/logout", async (SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();

            return Results.NoContent();
        }).RequireAuthorization();

        return app;
    }
}