using Arty.Api.Data.Entities;

namespace Arty.Api.Data.Identity.Entities;

public class User
{
    public string Id { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<OrganizationMembership> OrganizationMemberships { get; set; }
        = new List<OrganizationMembership>();

    public ICollection<UserExternalIdentity> ExternalIdentities { get; set; }
        = new List<UserExternalIdentity>();
}
