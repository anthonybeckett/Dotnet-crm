namespace Crm.Modules.Identity.Infrastructure.Provisioning;

public sealed class AdministratorOptions
{
    public const string SectionName = "Identity:Administrator";

    public string? Email { get; set; }

    public string? Password { get; set; }
}