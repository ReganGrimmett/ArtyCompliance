namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationScriptDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string Key { get; set; } =
        string.Empty;

    public string SourceType { get; set; } =
        string.Empty;

    public Guid OwnerOrganizationId { get; set; }

    public string Status { get; set; } =
        "Draft";

    public string? DraftMetadataJson { get; set; }

    public string? DraftContentCiphertext
    {
        get;
        set;
    }

    public string? DraftContentProtectionKeyId
    {
        get;
        set;
    }

    public string? DraftContentProtectionAlgorithm
    {
        get;
        set;
    }

    public string? DraftContentSha256 { get; set; }

    public string? DraftContractFingerprint
    {
        get;
        set;
    }

    public string? DraftFingerprint { get; set; }

    public int? DraftBaseVersionNumber { get; set; }

    public int? CurrentPublishedVersionNumber
    {
        get;
        set;
    }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid CreatedByUserId { get; set; }

    public Guid UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ICollection<ArtimationScriptVersion>
        Versions { get; set; } =
            new List<ArtimationScriptVersion>();
}

public sealed class ArtimationScriptVersion
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ScriptDefinitionId { get; set; }

    public int VersionNumber { get; set; }

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string RuntimeEngine { get; set; } =
        string.Empty;

    public string ContentCiphertext { get; set; } =
        string.Empty;

    public string ContentProtectionKeyId
    {
        get;
        set;
    } = string.Empty;

    public string ContentProtectionAlgorithm
    {
        get;
        set;
    } = string.Empty;

    public string ContentSha256 { get; set; } =
        string.Empty;

    public string ParametersJson { get; set; } =
        "[]";

    public string OutputsJson { get; set; } =
        "[]";

    public string RequiredModulesJson { get; set; } =
        "[]";

    public string RequiredRunnerCapabilitiesJson
    {
        get;
        set;
    } = "[]";

    public string ContractFingerprint { get; set; } =
        string.Empty;

    public string PublicationFingerprint
    {
        get;
        set;
    } = string.Empty;

    public Guid ValidationSnapshotId { get; set; }

    public Guid TestSnapshotId { get; set; }

    public Guid PublishedByUserId { get; set; }

    public DateTime PublishedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtimationScriptDefinition Definition
    {
        get;
        set;
    } = null!;
}

public sealed class ArtimationScriptValidationSnapshot
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ScriptDefinitionId { get; set; }

    public string DraftFingerprint { get; set; } =
        string.Empty;

    public string ContentSha256 { get; set; } =
        string.Empty;

    public string ContractFingerprint { get; set; } =
        string.Empty;

    public int ValidatorContractVersion
    {
        get;
        set;
    }

    public bool Succeeded { get; set; }

    public string DiagnosticsJson { get; set; } =
        "[]";

    public Guid ValidatedByUserId { get; set; }

    public DateTime ValidatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public string SnapshotFingerprint
    {
        get;
        set;
    } = string.Empty;
}

public sealed class ArtimationScriptTestSnapshot
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ScriptDefinitionId { get; set; }

    public Guid ValidationSnapshotId { get; set; }

    public string DraftFingerprint { get; set; } =
        string.Empty;

    public string ContentSha256 { get; set; } =
        string.Empty;

    public string ContractFingerprint { get; set; } =
        string.Empty;

    public Guid ExecutionId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid ConnectionId { get; set; }

    public Guid ConnectionVersionId { get; set; }

    public string ConnectionFingerprint
    {
        get;
        set;
    } = string.Empty;

    public Guid RunnerInstanceId { get; set; }

    public string RunnerType { get; set; } =
        string.Empty;

    public string RunnerApplicationVersion
    {
        get;
        set;
    } = string.Empty;

    public string RunnerBuildSha256 { get; set; } =
        string.Empty;

    public string RuntimeEngine { get; set; } =
        string.Empty;

    public bool Succeeded { get; set; }

    public string OutputManifestJson { get; set; } =
        "{}";

    public string OutputManifestFingerprint
    {
        get;
        set;
    } = string.Empty;

    public string? FailureCode { get; set; }

    public Guid TestedByUserId { get; set; }

    public DateTime TestedAtUtc { get; set; } =
        DateTime.UtcNow;

    public string SnapshotFingerprint
    {
        get;
        set;
    } = string.Empty;
}