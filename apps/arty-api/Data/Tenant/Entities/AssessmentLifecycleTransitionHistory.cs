namespace Arty.Api.Data.Tenant.Entities;

public sealed class AssessmentLifecycleTransitionHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public string FromStatus { get; set; } =
        string.Empty;

    public string ToStatus { get; set; } =
        string.Empty;

    public Guid? ActorUserId { get; set; }

    public string Reason { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}
