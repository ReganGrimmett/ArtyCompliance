namespace Arty.Api.Data.Tenant.Documents;

public sealed record CreateManagedDocumentDefinitionRequest(
    string StableKey,
    string Scope,
    string Name,
    string DocumentTypeKey,
    string CategoryKey,
    string? Description,
    string? MetadataSchemaJson,
    bool IsSystemBaseline = false);

public sealed record CreateManagedDocumentDefinitionVersionRequest(
    Guid ExpectedConcurrencyToken,
    string Name,
    string DocumentTypeKey,
    string CategoryKey,
    string? Description,
    string? MetadataSchemaJson,
    string? TemplateStorageObjectKey = null,
    string? TemplateContentType = null,
    long? TemplateFileSizeBytes = null,
    string? TemplateSha256Hash = null);

public sealed record PublishManagedDocumentDefinitionVersionRequest(
    Guid ExpectedConcurrencyToken);

public sealed record CreateManagedDocumentCategoryRequest(
    string StableKey,
    string Scope,
    string Name,
    int SortOrder,
    Guid? ParentCategoryId = null,
    bool IsSystemBaseline = false);

public sealed record DocumentationStackItemRequest(
    Guid ManagedDocumentDefinitionVersionId,
    int SortOrder,
    bool IsRequired = true,
    string? DisplayNameOverride = null);

public sealed record CreateDocumentationStackTemplateRequest(
    string StableKey,
    string Scope,
    string Name,
    string? Description,
    IReadOnlyList<DocumentationStackItemRequest> Items);

public sealed record CreateDocumentationStackTemplateVersionRequest(
    Guid ExpectedConcurrencyToken,
    string Name,
    string? Description,
    IReadOnlyList<DocumentationStackItemRequest> Items);

public sealed record PublishDocumentationStackTemplateVersionRequest(
    Guid ExpectedConcurrencyToken);

public sealed record CreateManagedDocumentRequest(
    Guid ManagedDocumentDefinitionVersionId,
    string Title,
    Guid? AssessmentId = null,
    Guid? CategoryId = null,
    int SortOrder = 0,
    string BindingMode = ManagedDocumentBindingModes.Independent,
    Guid? SourceManagedDocumentId = null,
    Guid? PinnedSourceDocumentVersionId = null,
    Guid? CarryForwardFromDocumentId = null);

public sealed record CreateManagedDocumentVersionRequest(
    Guid ExpectedConcurrencyToken,
    string FileName,
    string StorageObjectKey,
    string ContentType,
    long FileSizeBytes,
    string Sha256Hash,
    string? MetadataJson = null,
    string? Notes = null);

public sealed record SetManagedDocumentSecurityStateRequest(
    Guid ExpectedConcurrencyToken,
    string SecurityState);

public sealed record ManagedDocumentWorkflowRequest(
    Guid ExpectedConcurrencyToken,
    string? Comment = null);

public sealed record ManagedDocumentArchiveRequest(
    Guid ExpectedConcurrencyToken);

public sealed record CreateManagedDocumentMappingRequest(
    Guid ExpectedConcurrencyToken,
    string TargetType,
    Guid TargetId,
    Guid? ManagedDocumentVersionId = null,
    string? TargetStableKey = null,
    string RelationshipType = "Reference",
    int? PageStart = null,
    int? PageEnd = null,
    string? SectionAnchor = null,
    string? Notes = null,
    int SortOrder = 0);

public sealed record CreateFrameworkSourceDocumentLinkRequest(
    Guid FrameworkVersionId,
    Guid ManagedDocumentVersionId,
    string SourceRole,
    Guid? FrameworkNodeId = null,
    int? PageStart = null,
    int? PageEnd = null,
    string? SectionAnchor = null,
    bool IsPrimary = true);

public sealed record ManagedDocumentDefinitionResult(
    Guid DefinitionId,
    Guid VersionId,
    int VersionNumber,
    string State,
    Guid ConcurrencyToken);

public sealed record DocumentationStackTemplateResult(
    Guid TemplateId,
    Guid VersionId,
    int VersionNumber,
    string State,
    Guid ConcurrencyToken);

public sealed record ManagedDocumentResult(
    Guid DocumentId,
    Guid? CurrentVersionId,
    string WorkflowState,
    bool IsFinalized,
    bool IsArchived,
    Guid ConcurrencyToken);

public sealed record ManagedDocumentVersionResult(
    Guid DocumentId,
    Guid VersionId,
    int VersionNumber,
    string SecurityState,
    Guid ConcurrencyToken);

public sealed record FrameworkSourceDocumentResult(
    Guid FrameworkVersionId,
    Guid ManagedDocumentId,
    Guid ManagedDocumentVersionId,
    string SourceRole,
    Guid? FrameworkNodeId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string Sha256Hash,
    string StorageObjectKey,
    int? PageStart,
    int? PageEnd,
    string? SectionAnchor);

public sealed record ManagedDocumentExportResult(
    Guid ManagedDocumentId,
    Guid ManagedDocumentVersionId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string Sha256Hash,
    string StorageObjectKey);