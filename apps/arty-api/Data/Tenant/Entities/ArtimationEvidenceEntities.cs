namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationEvidenceMaterialization
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid JobId { get; set; }

    public Guid AttemptId { get; set; }

    public Guid ExecutionBindingId { get; set; }

    public Guid ExecutionId { get; set; }

    public Guid CorrelationId { get; set; }

    public string JobIdempotencyKey { get; set; } =
        string.Empty;

    public int AttemptNumber { get; set; }

    public Guid? RequestedByUserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public Guid? AssessmentId { get; set; }

    public Guid? OriginArtifactId { get; set; }

    public Guid? AssessmentArtifactRequirementId
    {
        get;
        set;
    }

    public Guid? FrameworkId { get; set; }

    public Guid? FrameworkVersionId { get; set; }

    public Guid ArtifactDefinitionId { get; set; }

    public Guid ArtifactDefinitionVersionId
    {
        get;
        set;
    }

    public string ArtifactDefinitionFingerprint
    {
        get;
        set;
    } = string.Empty;

    public string ArtifactMappingFingerprint
    {
        get;
        set;
    } = string.Empty;

    public Guid ArtimationDefinitionId { get; set; }

    public Guid ArtimationVersionId { get; set; }

    public string RecipeFingerprint { get; set; } =
        string.Empty;

    public string RecipeSourceType { get; set; } =
        string.Empty;

    public Guid? RecipeOwnerOrganizationId
    {
        get;
        set;
    }

    public Guid ConnectionId { get; set; }

    public Guid ConnectionVersionId { get; set; }

    public string ConnectionFingerprint { get; set; } =
        string.Empty;

    public string DestinationProfileFingerprint
    {
        get;
        set;
    } = string.Empty;

    public string CloudEnvironment { get; set; } =
        string.Empty;

    public string RunnerType { get; set; } =
        string.Empty;

    public Guid RunnerInstanceId { get; set; }

    public string RunnerApplicationVersion
    {
        get;
        set;
    } = string.Empty;

    public string RunnerBuildSha256 { get; set; } =
        string.Empty;

    public int CollectionVersionNumber { get; set; }

    public string OutputManifestFingerprint
    {
        get;
        set;
    } = string.Empty;

    public string State { get; set; } =
        "Preparing";

    public int OutputCount { get; set; }

    public int CompletedOutputCount { get; set; }

    public DateTime AuthorizedAtUtc { get; set; }

    public DateTime QueuedAtUtc { get; set; }

    public DateTime? ExecutionStartedAtUtc
    {
        get;
        set;
    }

    public DateTime ExecutionCompletedAtUtc
    {
        get;
        set;
    }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public ArtimationJob Job { get; set; } =
        null!;

    public ArtimationJobAttempt Attempt { get; set; } =
        null!;

    public ArtimationExecutionBinding
        ExecutionBinding { get; set; } =
            null!;

    public AssessmentArtifactRequirement?
        AssessmentArtifactRequirement
        {
            get;
            set;
        } = null!;

    public ICollection<ArtimationEvidenceOutput>
        Outputs { get; set; } =
            new List<ArtimationEvidenceOutput>();

    public ICollection<
        ArtimationEvidenceMappingSnapshot>
        MappingSnapshots { get; set; } =
            new List<
                ArtimationEvidenceMappingSnapshot>();
}

public sealed class ArtimationEvidenceOutput
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid MaterializationId { get; set; }

    public string OutputKey { get; set; } =
        string.Empty;

    public string Kind { get; set; } =
        string.Empty;

    public bool IsPrimary { get; set; }

    public Guid ArtifactId { get; set; }

    public Guid? UploadSessionId { get; set; }

    public Guid? ArtifactVersionId { get; set; }

    public string FileName { get; set; } =
        string.Empty;

    public string ContentType { get; set; } =
        string.Empty;

    public long ExpectedBytes { get; set; }

    public string ExpectedSha256 { get; set; } =
        string.Empty;

    public DateTime ObservedAtUtc { get; set; }

    public string SourceMetadataJson { get; set; } =
        "{}";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public ArtimationEvidenceMaterialization
        Materialization { get; set; } =
            null!;

    public Artifact Artifact { get; set; } =
        null!;

    public ArtifactUploadSession? UploadSession
    {
        get;
        set;
    }

    public ArtifactVersion? ArtifactVersion
    {
        get;
        set;
    }
}

public sealed class ArtimationEvidenceMappingSnapshot
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid MaterializationId { get; set; }

    public Guid SourceRequirementControlBindingId
    {
        get;
        set;
    }

    public Guid AssessmentFrameworkNodeId { get; set; }

    public Guid FrameworkVersionIdSnapshot
    {
        get;
        set;
    }

    public Guid LogicalNodeIdSnapshot { get; set; }

    public string NodeKeySnapshot { get; set; } =
        string.Empty;

    public string CodeSnapshot { get; set; } =
        string.Empty;

    public string TitleSnapshot { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtimationEvidenceMaterialization
        Materialization { get; set; } =
            null!;
}