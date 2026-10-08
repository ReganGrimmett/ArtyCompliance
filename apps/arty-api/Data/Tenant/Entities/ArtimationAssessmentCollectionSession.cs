namespace Arty.Api.Data.Tenant.Entities;

public static class ArtimationAssessmentCollectionSessionStates
{
    public const string Preparing = "Preparing";
    public const string Ready = "Ready";
}

/// <summary>Server-owned bounded authority for one same-Assessment multi-Artifact collection request.</summary>
public sealed class ArtimationAssessmentCollectionSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid AssessmentId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string RequestFingerprint { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public string State { get; set; } = ArtimationAssessmentCollectionSessionStates.Preparing;
    public string? ReusePolicyFingerprint { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ReadyAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public ICollection<ArtimationAssessmentCollectionSessionItem> Items { get; set; } = new List<ArtimationAssessmentCollectionSessionItem>();
}

/// <summary>One ordered selected Artifact and its durable admission outcome.</summary>
public sealed class ArtimationAssessmentCollectionSessionItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public int Ordinal { get; set; }
    public Guid ArtifactId { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? JobId { get; set; }
    public string? FailureCode { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public ArtimationAssessmentCollectionSession Session { get; set; } = null!;
}