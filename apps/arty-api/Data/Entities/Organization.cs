namespace Arty.Api.Data.Entities;

public class Organization
{
    public Guid Id { get; set; } = Guid.NewGuid();


    public string Name { get; set; } = string.Empty;


    public string Slug { get; set; } = string.Empty;


    public bool IsActive { get; set; } = true;


    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;


    public DateTime? UpdatedAtUtc { get; set; }


    public TenantDatabase? TenantDatabase { get; set; }


    public ICollection<OrganizationMembership> Memberships { get; set; }
        = new List<OrganizationMembership>();
    public ICollection<OrganizationIdentityProvider> IdentityProviders { get; set; }
        = new List<OrganizationIdentityProvider>();
}