namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentTeamMember
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    /*
     * User identity is owned by the control
     * plane. Dedicated tenant databases store
     * only its immutable Arty user identifier.
     */
    public Guid UserId { get; set; }

    public string Role { get; set; } =
        string.Empty;

    public bool IsActive { get; set; } =
        true;

    public DateTime AddedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Assessment Assessment { get; set; } =
        null!;
}