namespace Arty.Api.Data.Entities;

public sealed class ArtimationRunnerCapacityLease
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid RunnerRegistrationId { get; set; }

    public Guid RunnerInstanceId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid JobId { get; set; }

    public Guid AttemptId { get; set; }

    public Guid LeaseToken { get; set; }

    public DateTime AcquiredAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastRenewedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ReleasedAtUtc { get; set; }

    public string? ReleaseReason { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public ArtimationRunnerRegistration RunnerRegistration
    {
        get;
        set;
    } = null!;
}