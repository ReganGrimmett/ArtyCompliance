using Arty.Domain.Security;

namespace Arty.Api.Data.Entities;

public class OrganizationRelationship
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SourceOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public OrganizationRelationshipType RelationshipType { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Organization SourceOrganization { get; set; } = null!;

    public Organization TargetOrganization { get; set; } = null!;
}