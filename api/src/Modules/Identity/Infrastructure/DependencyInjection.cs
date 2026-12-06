using Crm.Modules.Identity.Application.Abstractions.Services;
using Crm.Modules.Identity.Infrastructure.Entities;
using Crm.Modules.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Infrastructure.Provisioning;
using Crm.Modules.Identity.Infrastructure.Services;

namespace Crm.Modules.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CrmDb")
                               ?? throw new InvalidOperationException("Connection string 'CrmDb' was not found.");

        services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(connectionString,
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "identity")));

        services.AddIdentityApiEndpoints<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<IdentityDbContext>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "Crm.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;

            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
        });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-XSRF-TOKEN";

            options.Cookie.Name = "Crm.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(IdentityPolicies.ManageUsers, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(IdentityRoles.Administrator));

            options.AddPolicy(IdentityPolicies.AccessCrm, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(IdentityRoles.Administrator, IdentityRoles.User));
        });
        
        services.Configure<AdministratorOptions>(configuration.GetSection(AdministratorOptions.SectionName));
        services.AddScoped<IdentityProvisioner>();
        services.AddScoped<IUserManagementService, UserManagementService>();

        return services;
    }
}