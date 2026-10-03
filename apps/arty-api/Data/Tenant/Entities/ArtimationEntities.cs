namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string Key { get; set; } =
        string.Empty;

    public string SourceType { get; set; } =
        string.Empty;

    public Guid? OwnerOrganizationId
    {
        get;
        set;
    }

    public string Status { get; set; } =
        "Draft";

    public string? DraftRecipeJson
    {
        get;
        set;
    }

    public int? DraftBaseVersionNumber
    {
        get;
        set;
    }

    public int? CurrentPublishedVersionNumber
    {
        get;
        set;
    }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ArtimationVersion>
        Versions { get; set; } =
            new List<ArtimationVersion>();
}

public sealed class ArtimationVersion
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtimationDefinitionId
    {
        get;
        set;
    }

    public int VersionNumber { get; set; }

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public int SchemaVersion { get; set; }

    public string RunnerType { get; set; } =
        string.Empty;

    public string ServiceType { get; set; } =
        string.Empty;

    public string RecipeJson { get; set; } =
        "{}";
    public int? ExecutablePlanSchemaVersion
    {
        get;
        set;
    }

    public string? ExecutablePlanJson
    {
        get;
        set;
    }

    public string? ExecutablePlanFingerprint
    {
        get;
        set;
    }

    public string? WorkflowCompatibilityMode
    {
        get;
        set;
    }

    public string SupportedCloudEnvironmentsJson
    {
        get;
        set;
    } = "[]";

    public string DestinationHostsJson
    {
        get;
        set;
    } = "[]";

    public string Fingerprint { get; set; } =
        string.Empty;

    public Guid? PublishedByUserId { get; set; }

    public DateTime PublishedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtimationDefinition Definition
    {
        get;
        set;
    } = null!;
}

public sealed class ArtimationConnection
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId
    {
        get;
        set;
    }

    public string Key { get; set; } =
        string.Empty;

    public string ServiceType { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        "Draft";

    public int? CurrentPublishedVersionNumber
    {
        get;
        set;
    }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? CreatedByUserId { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<ArtimationConnectionVersion>
        Versions { get; set; } =
            new List<ArtimationConnectionVersion>();
}

public sealed class ArtimationConnectionVersion
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtimationConnectionId
    {
        get;
        set;
    }

    public int VersionNumber { get; set; }

    public string CloudEnvironment { get; set; } =
        string.Empty;

    public string AuthenticationMode { get; set; } =
        string.Empty;

    /*
     * Opaque identifier only. Secret bytes are never stored
     * in the tenant database.
     */
    public string? CredentialReference
    {
        get;
        set;
    }

    public string ApprovedHostsJson
    {
        get;
        set;
    } = "[]";

    public string ApprovedScopesJson
    {
        get;
        set;
    } = "[]";

    public string ApprovedFileRootsJson
    {
        get;
        set;
    } = "[]";

    public string ApprovedRegistryRootsJson
    {
        get;
        set;
    } = "[]";

    public string MetadataJson
    {
        get;
        set;
    } = "{}";

    public string Fingerprint { get; set; } =
        string.Empty;

    public Guid? PublishedByUserId { get; set; }

    public DateTime PublishedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtimationConnection Connection
    {
        get;
        set;
    } = null!;
}

public sealed class ArtimationExecutionBinding
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ExecutionId { get; set; }

    public Guid CorrelationId { get; set; }

    public Guid? RequestedByUserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public Guid? AssessmentId { get; set; }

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

    /*
     * Recipe IDs may resolve to a Provider-owned tenant.
     * Deliberately no tenant-database FK is created.
     */
    public Guid ArtimationDefinitionId { get; set; }

    public Guid ArtimationVersionId { get; set; }

    public string RecipeSourceType { get; set; } =
        string.Empty;

    public Guid? RecipeOwnerOrganizationId
    {
        get;
        set;
    }

    public string RecipeFingerprint { get; set; } =
        string.Empty;
    public int? ExecutablePlanSchemaVersion
    {
        get;
        set;
    }

    public string? ExecutablePlanJson
    {
        get;
        set;
    }

    public string? ExecutablePlanFingerprint
    {
        get;
        set;
    }

    public string? WorkflowCompatibilityMode
    {
        get;
        set;
    }

    public string RunnerType { get; set; } =
        string.Empty;

    public string ServiceType { get; set; } =
        string.Empty;

    public Guid ConnectionId { get; set; }

    public Guid ConnectionVersionId { get; set; }

    public string ConnectionFingerprint
    {
        get;
        set;
    } = string.Empty;

    public string CloudEnvironment { get; set; } =
        string.Empty;

    public string DestinationProfileFingerprint
    {
        get;
        set;
    } = string.Empty;

    public string BindingFingerprint { get; set; } =
        string.Empty;

    public DateTime AuthorizedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ArtimationAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string EventType { get; set; } =
        string.Empty;

    public Guid? ArtimationDefinitionId { get; set; }

    public Guid? ArtimationVersionId { get; set; }

    public Guid? ArtimationScriptDefinitionId { get; set; }

    public Guid? ArtimationScriptVersionId { get; set; }

    public Guid? ConnectionId { get; set; }

    public Guid? ConnectionVersionId { get; set; }

    public Guid? ExecutionBindingId { get; set; }

    public Guid? AssessmentId { get; set; }

    public Guid? UserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string MetadataJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}