using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crm.Modules.Identity.Infrastructure.Provisioning;

public static class IdentityProvisioningExtensions
{
    public static async Task ProvisionIdentityAsync(this IHost host)
    {
        await using var scope = host.Services.CreateAsyncScope();

        var provisioner = scope.ServiceProvider.GetRequiredService<IdentityProvisioner>();

        await provisioner.ProvisionRolesAsync();
        await provisioner.ProvisionAdministratorAsync();
    }
}