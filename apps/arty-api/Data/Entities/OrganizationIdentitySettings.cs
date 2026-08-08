namespace Arty.Api.Data.Identity.Entities;

public class OrganizationIdentitySettings
{
    public Guid Id { get; set; }

    public Guid OrganizationId { get; set; }

    public string AuthenticationMode { get; set; } = "Local";

    public string? EntraTenantId { get; set; }

    public string? EntraClientId { get; set; }

    public bool EntraEnabled { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}