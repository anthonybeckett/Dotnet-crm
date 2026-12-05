using Crm.Modules.Identity.Application.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace Crm.Api.Endpoints.Identity;

public static class IdentityEndpointConventionExtensions
{
    public static IEndpointConventionBuilder RestrictRegistration(this IEndpointConventionBuilder builder)
    {
        builder.Add(endpoint =>
        {
            if (endpoint is not RouteEndpointBuilder routeEndpoint)
            {
                return;
            }

            if (routeEndpoint.RoutePattern.RawText?.EndsWith("/register", StringComparison.OrdinalIgnoreCase) != true)
            {
                return;
            }

            endpoint.Metadata.Add(new AuthorizeAttribute(IdentityPolicies.ManageUsers));
        });

        return builder;
    }
}