namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationScriptTestRun
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ScriptDefinitionId { get; set; }

    public Guid ValidationSnapshotId { get; set; }

    public Guid ExecutionId { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ConnectionId { get; set; }

    public Guid ConnectionVersionId { get; set; }

    public string ConnectionFingerprint { get; set; } =
        string.Empty;

    public string CloudEnvironment { get; set; } =
        string.Empty;

    public string DraftFingerprint { get; set; } =
        string.Empty;

    public string ContentSha256 { get; set; } =
        string.Empty;

    public string ContractFingerprint { get; set; } =
        string.Empty;

    public string RuntimeEngine { get; set; } =
        string.Empty;

    public string ParametersJson { get; set; } =
        "{}";

    public Guid ScriptConcurrencyTokenAtQueue
    {
        get;
        set;
    }

    public int TimeoutSeconds { get; set; }

    public string State { get; set; } =
        "Queued";

    public Guid RequestedByUserId { get; set; }

    public Guid RequestedActorOrganizationId
    {
        get;
        set;
    }

    public string RequestedAccessPath { get; set; } =
        string.Empty;

    public string? RequestedDesignation { get; set; }

    public Guid? RequestedAccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? RunnerInstanceId { get; set; }

    public Guid? TargetMachineId { get; set; }

    public Guid? AttemptId { get; set; }

    public string? RunnerApplicationVersion
    {
        get;
        set;
    }

    public string? RunnerBuildSha256 { get; set; }

    public Guid? LeaseToken { get; set; }

    public DateTime? LeaseExpiresAtUtc { get; set; }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CancellationRequestedAtUtc
    {
        get;
        set;
    }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid? TestSnapshotId { get; set; }

    public string? FailureCode { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}