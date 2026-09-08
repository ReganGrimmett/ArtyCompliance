namespace Arty.Api.Data.Tenant.Entities;

public sealed class OrganizationArtifactObjectiveMapping
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ArtifactId { get; set; }

    public Guid FrameworkId { get; set; }

    /*
     * Exact framework version used when this mapping was
     * established.
     */
    public Guid FrameworkVersionId { get; set; }

    /*
     * Version-specific FrameworkNode identity.
     */
    public Guid FrameworkNodeId { get; set; }

    /*
     * Stable semantic identity that survives framework
     * version replacement.
     */
    public Guid LogicalNodeId { get; set; }

    public string ObjectiveCodeSnapshot { get; set; } =
        string.Empty;

    public string ObjectiveTitleSnapshot { get; set; } =
        string.Empty;

    public string? ControlCodeSnapshot { get; set; }

    public string? ControlTitleSnapshot { get; set; }

    public string? DomainTitleSnapshot { get; set; }

    /*
     * Human explanation for why this Artifact is relevant
     * to the mapped Objective.
     */
    public string? MappingRationale { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class OrganizationArtifactConfiguration
{
    /*
     * One configuration record per canonical Artifact.
     */
    public Guid ArtifactId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    /*
     * Advisory collection expectations.
     *
     * These values never override ArtifactUploadValidator.
     */
    public string? ExpectedFileNamePattern { get; set; }

    public string ExpectedFileExtensionsJson { get; set; } =
        "[]";

    /*
     * Plaintext values remain derived compatibility/search mirrors.
     * Structured JSON is authoritative after governed rich-text edit.
     */
    public string? CollectionInstructions { get; set; }

    public int? CollectionInstructionsSchemaVersion { get; set; }

    public string? CollectionInstructionsJson { get; set; }

    public string? ReviewerGuidance { get; set; }

    public int? ReviewerGuidanceSchemaVersion { get; set; }

    public string? ReviewerGuidanceJson { get; set; }

    /*
     * Optional immutable Artimation recipe binding.
     */
    public Guid? ArtimationDefinitionId { get; set; }

    public Guid? ArtimationVersionId { get; set; }

    /*
     * Stable integration reference. The connection remains
     * governed by its own authorization and lifecycle.
     */
    public Guid? IntegrationConnectionId { get; set; }

    public string? ScheduleExpression { get; set; }

    public string AutomationConfigurationJson { get; set; } =
        "{}";

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}
