namespace Arty.Api.Data.Tenant.Documents;

public static class ManagedDocumentScopes
{
    public const string Arty = "Arty";
    public const string Provider = "Provider";
    public const string Organization = "Organization";
}

public static class ManagedDocumentDefinitionStates
{
    public const string Draft = "Draft";
    public const string Published = "Published";
}

public static class ManagedDocumentWorkflowStates
{
    public const string Draft = "Draft";
    public const string InReview = "InReview";
    public const string Rejected = "Rejected";
    public const string Approved = "Approved";
    public const string Finalized = "Finalized";
}

public static class ManagedDocumentSecurityStates
{
    public const string Quarantined = "Quarantined";
    public const string Clean = "Clean";
    public const string Rejected = "Rejected";
}

public static class ManagedDocumentBindingModes
{
    public const string Independent = "Independent";
    public const string Live = "Live";
    public const string Pinned = "Pinned";
}

public static class ManagedDocumentTypes
{
    public const string General = "General";
    public const string FrameworkSource = "FrameworkSource";
    public const string Policy = "Policy";
    public const string Procedure = "Procedure";
    public const string Plan = "Plan";
    public const string Diagram = "Diagram";
    public const string Report = "Report";
    public const string SystemSecurityPlan = "SystemSecurityPlan";
}

public static class FrameworkSourceRoles
{
    public const string AssessmentGuide = "AssessmentGuide";
    public const string ScopingGuide = "ScopingGuide";
    public const string ModelOverview = "ModelOverview";
    public const string Reference = "Reference";
}

public sealed class ManagedDocumentDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string StableKey { get; set; } = string.Empty;

    public string Scope { get; set; } = string.Empty;

    public Guid TargetOrganizationId { get; set; }

    public Guid? OwnerOrganizationId { get; set; }

    public Guid? CurrentPublishedVersionId { get; set; }

    public int NextVersionNumber { get; set; } = 1;

    public bool IsSystemBaseline { get; set; }

    public bool IsArchived { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    public Guid? ArchivedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class ManagedDocumentDefinitionVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ManagedDocumentDefinitionId { get; set; }

    public int VersionNumber { get; set; }

    public string State { get; set; } =
        ManagedDocumentDefinitionStates.Draft;

    public string Name { get; set; } = string.Empty;

    public string DocumentTypeKey { get; set; } =
        ManagedDocumentTypes.General;

    public string CategoryKey { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? MetadataSchemaJson { get; set; }

    public string? TemplateStorageObjectKey { get; set; }

    public string? TemplateContentType { get; set; }

    public long? TemplateFileSizeBytes { get; set; }

    public string? TemplateSha256Hash { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public Guid? PublishedByUserId { get; set; }
}

public sealed class ManagedDocumentCategory
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string StableKey { get; set; } = string.Empty;

    public string Scope { get; set; } = string.Empty;

    public Guid TargetOrganizationId { get; set; }

    public Guid? OwnerOrganizationId { get; set; }

    public Guid? ParentCategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsSystemBaseline { get; set; }

    public bool IsArchived { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class DocumentationStackTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string StableKey { get; set; } = string.Empty;

    public string Scope { get; set; } = string.Empty;

    public Guid TargetOrganizationId { get; set; }

    public Guid? OwnerOrganizationId { get; set; }

    public Guid? CurrentPublishedVersionId { get; set; }

    public int NextVersionNumber { get; set; } = 1;

    public bool IsArchived { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class DocumentationStackTemplateVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid DocumentationStackTemplateId { get; set; }

    public int VersionNumber { get; set; }

    public string State { get; set; } =
        ManagedDocumentDefinitionStates.Draft;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public Guid? PublishedByUserId { get; set; }
}

public sealed class DocumentationStackTemplateItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid DocumentationStackTemplateVersionId { get; set; }

    public Guid ManagedDocumentDefinitionVersionId { get; set; }

    public int SortOrder { get; set; }

    public bool IsRequired { get; set; } = true;

    public string? DisplayNameOverride { get; set; }
}

public sealed class ManagedDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ManagedDocumentDefinitionVersionId { get; set; }

    public Guid? AssessmentId { get; set; }

    public Guid? CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public string BindingMode { get; set; } =
        ManagedDocumentBindingModes.Independent;

    public Guid? SourceManagedDocumentId { get; set; }

    public Guid? PinnedSourceDocumentVersionId { get; set; }

    public Guid? CarryForwardFromDocumentId { get; set; }

    public Guid? CurrentVersionId { get; set; }

    public int NextVersionNumber { get; set; } = 1;

    public Guid? CurrentContentRevisionId { get; set; }

    public int NextContentRevisionNumber { get; set; } = 1;

    public Guid? ReviewDocumentVersionId { get; set; }

    public Guid? ReviewContentRevisionId { get; set; }

    public Guid? FinalizedDocumentVersionId { get; set; }

    public Guid? FinalizedContentRevisionId { get; set; }

    public string WorkflowState { get; set; } =
        ManagedDocumentWorkflowStates.Draft;

    public bool IsFinalized { get; set; }

    public DateTime? FinalizedAtUtc { get; set; }

    public Guid? FinalizedByUserId { get; set; }

    public bool IsArchived { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    public Guid? ArchivedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class ManagedDocumentVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ManagedDocumentId { get; set; }

    public int VersionNumber { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string StorageObjectKey { get; set; } = string.Empty;

    public string ContentType { get; set; } =
        "application/octet-stream";

    public long FileSizeBytes { get; set; }

    public string Sha256Hash { get; set; } = string.Empty;

    public string SecurityState { get; set; } =
        ManagedDocumentSecurityStates.Quarantined;

    public string? MetadataJson { get; set; }

    public string? Notes { get; set; }

    public DateTime? ScanCompletedAtUtc { get; set; }

    public Guid? ScanResultByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }
}

public sealed class ManagedDocumentMapping
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ManagedDocumentId { get; set; }

    public Guid? ManagedDocumentVersionId { get; set; }

    public string TargetType { get; set; } = string.Empty;

    public Guid TargetId { get; set; }

    public string? TargetStableKey { get; set; }

    public string RelationshipType { get; set; } = "Reference";

    public int? PageStart { get; set; }

    public int? PageEnd { get; set; }

    public string? SectionAnchor { get; set; }

    public string? Notes { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }
}

public sealed class FrameworkSourceDocumentLink
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid FrameworkVersionId { get; set; }

    public Guid ManagedDocumentVersionId { get; set; }

    public string SourceRole { get; set; } =
        FrameworkSourceRoles.Reference;

    public Guid? FrameworkNodeId { get; set; }

    public int? PageStart { get; set; }

    public int? PageEnd { get; set; }

    public string? SectionAnchor { get; set; }

    public bool IsPrimary { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }
}

public sealed class ManagedDocumentRegistryAuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public Guid? ManagedDocumentId { get; set; }

    public Guid? ManagedDocumentVersionId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? FromState { get; set; }

    public string? ToState { get; set; }

    public string? DetailJson { get; set; }

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } = string.Empty;

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}