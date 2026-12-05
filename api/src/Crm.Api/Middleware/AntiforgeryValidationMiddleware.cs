using Microsoft.AspNetCore.Antiforgery;

namespace Crm.Api.Middleware;

public class AntiforgeryValidationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (context.Request.Path.StartsWithSegments("/api") && context.GetEndpoint() is not null &&
            RequiresValidation(context.Request.Method))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                await Results.Problem(
                        statusCode: StatusCodes.Status400BadRequest,
                        title: "Antiforgery validation failed.",
                        detail: "The antiforgery token is missing or invalid.")
                    .ExecuteAsync(context);

                return;
            }
        }

        await next(context);
    }

    private static bool RequiresValidation(string method)
    {
        return !HttpMethods.IsGet(method)
               && !HttpMethods.IsHead(method)
               && !HttpMethods.IsOptions(method)
               && !HttpMethods.IsTrace(method);
    }
}