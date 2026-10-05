namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationRecipeTestSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid RecipeDefinitionId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public string Fingerprint { get; set; } = string.Empty;
}
public sealed class ArtimationRecipeTestRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public Guid SnapshotId { get; set; }
    public string RequestFingerprint { get; set; } = string.Empty;
    public Guid TargetOrganizationId { get; set; }
    public Guid RecipeDefinitionId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid RequestedActorOrganizationId { get; set; }
    public Guid ExecutionId { get; set; } = Guid.NewGuid();
    public string State { get; set; } = "Queued";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime AdmittedNotAfterUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public bool CancellationRequested { get; set; }
    public Guid? RunnerInstanceId { get; set; }
    public Guid? TargetMachineId { get; set; }
    public Guid? AttemptId { get; set; }
    public Guid? LeaseToken { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public string? RunnerApplicationVersion { get; set; }
    public string? RunnerBuildSha256 { get; set; }
    public string? FailureCode { get; set; }
    public string? CompletionFingerprint { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}
public sealed class ArtimationRecipeTestInvocation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TestRunId { get; set; }
    public Guid? AdmissionToken { get; set; }
    public Guid AttemptId { get; set; }
    public string FramePath { get; set; } = string.Empty;
    public string NodeId { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public int ActionVersion { get; set; }
    public string InputsJson { get; set; } = "{}";
    public string InputFingerprint { get; set; } = string.Empty;
    public string State { get; set; } = "Running";
    public DateTime StartedAtUtc { get; set; }
    public DateTime NotAfterUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? OutputsJson { get; set; }
    public string? OutcomeFingerprint { get; set; }
    public string? FailureCode { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}
