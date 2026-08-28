namespace Arty.Api.Data.Tenant.Entities;

public sealed class AssessmentAssessorAssignment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    /*
     * Canonical Arty user identity is owned by the control plane.
     * Tenant databases persist only the stable identifier.
     */
    public Guid AssessorUserId { get; set; }

    public bool IsLead { get; set; }

    public bool IsActive { get; set; } =
        true;

    public Guid AssignedByUserId { get; set; }

    public DateTime AssignedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? RemovedByUserId { get; set; }

    public DateTime? RemovedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Assessment Assessment { get; set; } =
        null!;
}