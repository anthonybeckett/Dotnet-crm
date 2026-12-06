using Crm.Modules.Identity.Application.Commands.CreateUser;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Modules.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CreateUserCommand>, CreateUserValidator>();
        services.AddScoped<CreateUserCommandExecutor>();

        return services;
    }
}