namespace Arty.Api.Data.Entities;

public class OrganizationIdentityProvider
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public IdentityProviderType ProviderType { get; set; }

    public string Issuer { get; set; } = string.Empty;

    public string? ExternalTenantId { get; set; }

    public bool IsEnabled { get; set; } = true;

    public bool RequireSso { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Organization Organization { get; set; } = null!;
}
