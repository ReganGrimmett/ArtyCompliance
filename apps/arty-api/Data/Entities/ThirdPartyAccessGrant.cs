using Arty.Api.Data.Identity.Entities;
using Arty.Domain.Security;

namespace Arty.Api.Data.Entities;

public class ThirdPartyAccessGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public Guid TargetOrganizationId { get; set; }
    /*
     * Optional assessment-level authorization scope.
     *
     * TargetOrganizationId remains the tenant boundary.
     * AssessmentId references data in the target tenant's
     * dedicated database and intentionally has no control-plane FK.
     */
    public Guid? AssessmentId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid? OrganizationRelationshipId { get; set; }

    public Guid RoleId { get; set; }

    public AccessPath AccessPath { get; set; }

    public AccessDesignation? Designation { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public User User { get; set; } = null!;

    public Organization TargetOrganization { get; set; } = null!;

    public Organization? ActorOrganization { get; set; }

    public OrganizationRelationship? OrganizationRelationship { get; set; }

    public ArtyRole Role { get; set; } = null!;
}