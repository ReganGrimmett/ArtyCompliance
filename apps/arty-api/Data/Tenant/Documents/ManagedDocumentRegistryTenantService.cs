using System.Text.Json;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Documents;

public sealed class ManagedDocumentRegistryException
    : Exception
{
    public ManagedDocumentRegistryException(
        int statusCode,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}

public sealed class ManagedDocumentRegistryTenantService
{
    private readonly ICurrentSecurityContext
        _currentSecurityContext;

    public ManagedDocumentRegistryTenantService(
        ICurrentSecurityContext currentSecurityContext)
    {
        _currentSecurityContext =
            currentSecurityContext;
    }

    public async Task<ManagedDocumentDefinitionResult>
        CreateDefinitionAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateManagedDocumentDefinitionRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var stableKey =
            NormalizeStableKey(request.StableKey);

        var scope =
            NormalizeScope(request.Scope);

        var ownerOrganizationId =
            ResolveOwnerOrganizationId(
                context,
                organizationId,
                scope);

        RequireText(
            request.Name,
            "Document definition name is required.");

        RequireText(
            request.DocumentTypeKey,
            "Document type is required.");

        var metadataSchema =
            NormalizeJson(
                request.MetadataSchemaJson,
                "Metadata schema");

        var exists =
            await db.ManagedDocumentDefinitions
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.Scope == scope &&
                        x.OwnerOrganizationId ==
                            ownerOrganizationId &&
                        x.StableKey == stableKey,
                    cancellationToken);

        if (exists)
        {
            throw Conflict(
                "A document definition with the same scope, owner, and stable key already exists.");
        }

        if (request.IsSystemBaseline &&
            scope != ManagedDocumentScopes.Arty)
        {
            throw BadRequest(
                "Only Arty-owned definitions may be marked as system baselines.");
        }

        var definition =
            new ManagedDocumentDefinition
            {
                StableKey = stableKey,
                Scope = scope,
                TargetOrganizationId =
                    organizationId,
                OwnerOrganizationId =
                    ownerOrganizationId,
                IsSystemBaseline =
                    request.IsSystemBaseline,
                NextVersionNumber = 2,
                CreatedByUserId =
                    context.UserId
            };

        var version =
            new ManagedDocumentDefinitionVersion
            {
                ManagedDocumentDefinitionId =
                    definition.Id,
                VersionNumber = 1,
                State =
                    ManagedDocumentDefinitionStates
                        .Draft,
                Name = request.Name.Trim(),
                DocumentTypeKey =
                    request.DocumentTypeKey.Trim(),
                CategoryKey =
                    NormalizeOptionalKey(
                        request.CategoryKey),
                Description =
                    request.Description?.Trim()
                    ?? string.Empty,
                MetadataSchemaJson =
                    metadataSchema,
                CreatedByUserId =
                    context.UserId
            };

        db.ManagedDocumentDefinitions
            .Add(definition);

        db.ManagedDocumentDefinitionVersions
            .Add(version);

        AddAudit(
            db,
            context,
            organizationId,
            "DocumentDefinition",
            definition.Id,
            "Created",
            null,
            ManagedDocumentDefinitionStates.Draft,
            detail: new
            {
                definition.StableKey,
                definition.Scope,
                definition.OwnerOrganizationId,
                VersionId = version.Id,
                version.VersionNumber
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new ManagedDocumentDefinitionResult(
            definition.Id,
            version.Id,
            version.VersionNumber,
            version.State,
            definition.ConcurrencyToken);
    }

    public async Task<ManagedDocumentDefinitionResult>
        CreateDefinitionVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid definitionId,
            CreateManagedDocumentDefinitionVersionRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var definition =
            await db.ManagedDocumentDefinitions
                .SingleOrDefaultAsync(
                    x => x.Id == definitionId,
                    cancellationToken)
                ?? throw NotFound(
                    "Document definition was not found.");

        RequireTarget(
            definition.TargetOrganizationId,
            organizationId);

        RequireNotArchived(
            definition.IsArchived,
            "Document definition");

        RequireConcurrency(
            definition.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireText(
            request.Name,
            "Document definition name is required.");

        RequireText(
            request.DocumentTypeKey,
            "Document type is required.");

        var metadataSchema =
            NormalizeJson(
                request.MetadataSchemaJson,
                "Metadata schema");

        ValidateTemplateMetadata(
            organizationId,
            request.TemplateStorageObjectKey,
            request.TemplateFileSizeBytes,
            request.TemplateSha256Hash);

        var version =
            new ManagedDocumentDefinitionVersion
            {
                ManagedDocumentDefinitionId =
                    definition.Id,
                VersionNumber =
                    definition.NextVersionNumber,
                State =
                    ManagedDocumentDefinitionStates
                        .Draft,
                Name = request.Name.Trim(),
                DocumentTypeKey =
                    request.DocumentTypeKey.Trim(),
                CategoryKey =
                    NormalizeOptionalKey(
                        request.CategoryKey),
                Description =
                    request.Description?.Trim()
                    ?? string.Empty,
                MetadataSchemaJson =
                    metadataSchema,
                TemplateStorageObjectKey =
                    request.TemplateStorageObjectKey?
                        .Trim(),
                TemplateContentType =
                    request.TemplateContentType?
                        .Trim(),
                TemplateFileSizeBytes =
                    request.TemplateFileSizeBytes,
                TemplateSha256Hash =
                    NormalizeOptionalHash(
                        request.TemplateSha256Hash),
                CreatedByUserId =
                    context.UserId
            };

        definition.NextVersionNumber++;
        definition.ConcurrencyToken =
            Guid.NewGuid();

        db.ManagedDocumentDefinitionVersions
            .Add(version);

        AddAudit(
            db,
            context,
            organizationId,
            "DocumentDefinition",
            definition.Id,
            "VersionCreated",
            null,
            ManagedDocumentDefinitionStates.Draft,
            detail: new
            {
                VersionId = version.Id,
                version.VersionNumber
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new ManagedDocumentDefinitionResult(
            definition.Id,
            version.Id,
            version.VersionNumber,
            version.State,
            definition.ConcurrencyToken);
    }

    public async Task<ManagedDocumentDefinitionResult>
        PublishDefinitionVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid definitionId,
            Guid versionId,
            PublishManagedDocumentDefinitionVersionRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var definition =
            await db.ManagedDocumentDefinitions
                .SingleOrDefaultAsync(
                    x => x.Id == definitionId,
                    cancellationToken)
                ?? throw NotFound(
                    "Document definition was not found.");

        RequireTarget(
            definition.TargetOrganizationId,
            organizationId);

        RequireNotArchived(
            definition.IsArchived,
            "Document definition");

        RequireConcurrency(
            definition.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        var version =
            await db.ManagedDocumentDefinitionVersions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == versionId &&
                        x.ManagedDocumentDefinitionId ==
                            definitionId,
                    cancellationToken)
                ?? throw NotFound(
                    "Document definition version was not found.");

        if (version.State !=
            ManagedDocumentDefinitionStates.Draft)
        {
            throw Conflict(
                "Only a draft document definition version may be published.");
        }

        version.State =
            ManagedDocumentDefinitionStates
                .Published;

        version.PublishedAtUtc =
            DateTime.UtcNow;

        version.PublishedByUserId =
            context.UserId;

        definition.CurrentPublishedVersionId =
            version.Id;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            db,
            context,
            organizationId,
            "DocumentDefinition",
            definition.Id,
            "VersionPublished",
            ManagedDocumentDefinitionStates.Draft,
            ManagedDocumentDefinitionStates.Published,
            detail: new
            {
                VersionId = version.Id,
                version.VersionNumber
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new ManagedDocumentDefinitionResult(
            definition.Id,
            version.Id,
            version.VersionNumber,
            version.State,
            definition.ConcurrencyToken);
    }

    public async Task<Guid>
        CreateCategoryAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateManagedDocumentCategoryRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var stableKey =
            NormalizeStableKey(request.StableKey);

        var scope =
            NormalizeScope(request.Scope);

        var ownerOrganizationId =
            ResolveOwnerOrganizationId(
                context,
                organizationId,
                scope);

        RequireText(
            request.Name,
            "Document category name is required.");

        if (request.SortOrder < 0)
        {
            throw BadRequest(
                "Document category sort order cannot be negative.");
        }

        if (request.ParentCategoryId.HasValue)
        {
            var parentExists =
                await db.ManagedDocumentCategories
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                request.ParentCategoryId
                                    .Value &&
                            x.TargetOrganizationId ==
                                organizationId &&
                            !x.IsArchived,
                        cancellationToken);

            if (!parentExists)
            {
                throw NotFound(
                    "Parent document category was not found.");
            }
        }

        var duplicate =
            await db.ManagedDocumentCategories
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.Scope == scope &&
                        x.OwnerOrganizationId ==
                            ownerOrganizationId &&
                        x.StableKey == stableKey,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "A document category with the same scope, owner, and stable key already exists.");
        }

        var category =
            new ManagedDocumentCategory
            {
                StableKey = stableKey,
                Scope = scope,
                TargetOrganizationId =
                    organizationId,
                OwnerOrganizationId =
                    ownerOrganizationId,
                ParentCategoryId =
                    request.ParentCategoryId,
                Name = request.Name.Trim(),
                SortOrder = request.SortOrder,
                IsSystemBaseline =
                    request.IsSystemBaseline,
                CreatedByUserId =
                    context.UserId
            };

        db.ManagedDocumentCategories
            .Add(category);

        AddAudit(
            db,
            context,
            organizationId,
            "DocumentCategory",
            category.Id,
            "Created",
            null,
            null,
            detail: new
            {
                category.StableKey,
                category.Scope,
                category.OwnerOrganizationId
            });

        await SaveAsync(
            db,
            cancellationToken);

        return category.Id;
    }

    public async Task<DocumentationStackTemplateResult>
        CreateStackTemplateAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateDocumentationStackTemplateRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var stableKey =
            NormalizeStableKey(request.StableKey);

        var scope =
            NormalizeScope(request.Scope);

        var ownerOrganizationId =
            ResolveOwnerOrganizationId(
                context,
                organizationId,
                scope);

        RequireText(
            request.Name,
            "Documentation stack name is required.");

        await ValidateStackItemsAsync(
            db,
            request.Items,
            cancellationToken);

        var duplicate =
            await db.DocumentationStackTemplates
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.Scope == scope &&
                        x.OwnerOrganizationId ==
                            ownerOrganizationId &&
                        x.StableKey == stableKey,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "A documentation stack with the same scope, owner, and stable key already exists.");
        }

        var template =
            new DocumentationStackTemplate
            {
                StableKey = stableKey,
                Scope = scope,
                TargetOrganizationId =
                    organizationId,
                OwnerOrganizationId =
                    ownerOrganizationId,
                NextVersionNumber = 2,
                CreatedByUserId =
                    context.UserId
            };

        var version =
            new DocumentationStackTemplateVersion
            {
                DocumentationStackTemplateId =
                    template.Id,
                VersionNumber = 1,
                State =
                    ManagedDocumentDefinitionStates.Draft,
                Name = request.Name.Trim(),
                Description =
                    request.Description?.Trim()
                    ?? string.Empty,
                CreatedByUserId =
                    context.UserId
            };

        db.DocumentationStackTemplates
            .Add(template);

        db.DocumentationStackTemplateVersions
            .Add(version);

        AddStackItems(
            db,
            version.Id,
            request.Items);

        AddAudit(
            db,
            context,
            organizationId,
            "DocumentationStackTemplate",
            template.Id,
            "Created",
            null,
            ManagedDocumentDefinitionStates.Draft,
            detail: new
            {
                template.StableKey,
                VersionId = version.Id
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new DocumentationStackTemplateResult(
            template.Id,
            version.Id,
            version.VersionNumber,
            version.State,
            template.ConcurrencyToken);
    }

    public async Task<DocumentationStackTemplateResult>
        CreateStackTemplateVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid templateId,
            CreateDocumentationStackTemplateVersionRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var template =
            await db.DocumentationStackTemplates
                .SingleOrDefaultAsync(
                    x => x.Id == templateId,
                    cancellationToken)
                ?? throw NotFound(
                    "Documentation stack template was not found.");

        RequireTarget(
            template.TargetOrganizationId,
            organizationId);

        RequireNotArchived(
            template.IsArchived,
            "Documentation stack template");

        RequireConcurrency(
            template.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireText(
            request.Name,
            "Documentation stack name is required.");

        await ValidateStackItemsAsync(
            db,
            request.Items,
            cancellationToken);

        var version =
            new DocumentationStackTemplateVersion
            {
                DocumentationStackTemplateId =
                    template.Id,
                VersionNumber =
                    template.NextVersionNumber,
                State =
                    ManagedDocumentDefinitionStates.Draft,
                Name = request.Name.Trim(),
                Description =
                    request.Description?.Trim()
                    ?? string.Empty,
                CreatedByUserId =
                    context.UserId
            };

        template.NextVersionNumber++;
        template.ConcurrencyToken =
            Guid.NewGuid();

        db.DocumentationStackTemplateVersions
            .Add(version);

        AddStackItems(
            db,
            version.Id,
            request.Items);

        AddAudit(
            db,
            context,
            organizationId,
            "DocumentationStackTemplate",
            template.Id,
            "VersionCreated",
            null,
            ManagedDocumentDefinitionStates.Draft,
            detail: new
            {
                VersionId = version.Id,
                version.VersionNumber
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new DocumentationStackTemplateResult(
            template.Id,
            version.Id,
            version.VersionNumber,
            version.State,
            template.ConcurrencyToken);
    }

    public async Task<DocumentationStackTemplateResult>
        PublishStackTemplateVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid templateId,
            Guid versionId,
            PublishDocumentationStackTemplateVersionRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var template =
            await db.DocumentationStackTemplates
                .SingleOrDefaultAsync(
                    x => x.Id == templateId,
                    cancellationToken)
                ?? throw NotFound(
                    "Documentation stack template was not found.");

        RequireTarget(
            template.TargetOrganizationId,
            organizationId);

        RequireNotArchived(
            template.IsArchived,
            "Documentation stack template");

        RequireConcurrency(
            template.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        var version =
            await db.DocumentationStackTemplateVersions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == versionId &&
                        x.DocumentationStackTemplateId ==
                            templateId,
                    cancellationToken)
                ?? throw NotFound(
                    "Documentation stack version was not found.");

        if (version.State !=
            ManagedDocumentDefinitionStates.Draft)
        {
            throw Conflict(
                "Only a draft documentation stack version may be published.");
        }

        version.State =
            ManagedDocumentDefinitionStates.Published;

        version.PublishedAtUtc =
            DateTime.UtcNow;

        version.PublishedByUserId =
            context.UserId;

        template.CurrentPublishedVersionId =
            version.Id;

        template.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            db,
            context,
            organizationId,
            "DocumentationStackTemplate",
            template.Id,
            "VersionPublished",
            ManagedDocumentDefinitionStates.Draft,
            ManagedDocumentDefinitionStates.Published,
            detail: new
            {
                VersionId = version.Id,
                version.VersionNumber
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new DocumentationStackTemplateResult(
            template.Id,
            version.Id,
            version.VersionNumber,
            version.State,
            template.ConcurrencyToken);
    }

    public async Task<ManagedDocumentResult>
        CreateDocumentAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateManagedDocumentRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        RequireText(
            request.Title,
            "Document title is required.");

        if (request.SortOrder < 0)
        {
            throw BadRequest(
                "Document sort order cannot be negative.");
        }

        var definitionVersion =
            await db.ManagedDocumentDefinitionVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            request
                                .ManagedDocumentDefinitionVersionId &&
                        x.State ==
                            ManagedDocumentDefinitionStates
                                .Published,
                    cancellationToken)
                ?? throw Conflict(
                    "The selected document definition version is not published.");

        if (
            string.Equals(
                definitionVersion.DocumentTypeKey,
                ManagedDocumentTypes.SystemSecurityPlan,
                StringComparison.Ordinal)
        )
        {
            throw Conflict(
                "System Security Plan documents must be initialized through the dedicated Assessment SSP API.");
        }

        var definitionActive =
            await db.ManagedDocumentDefinitions
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            definitionVersion
                                .ManagedDocumentDefinitionId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        !x.IsArchived,
                    cancellationToken);

        if (!definitionActive)
        {
            throw Conflict(
                "The selected document definition is unavailable in the target workspace.");
        }

        if (request.AssessmentId.HasValue)
        {
            var assessmentExists =
                await db.Assessments
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                request.AssessmentId.Value,
                        cancellationToken);

            if (!assessmentExists)
            {
                throw NotFound(
                    "Assessment was not found.");
            }
        }

        if (request.CategoryId.HasValue)
        {
            var categoryExists =
                await db.ManagedDocumentCategories
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                request.CategoryId.Value &&
                            x.TargetOrganizationId ==
                                organizationId &&
                            !x.IsArchived,
                        cancellationToken);

            if (!categoryExists)
            {
                throw NotFound(
                    "Document category was not found.");
            }
        }

        await ValidateBindingAsync(
            db,
            request.BindingMode,
            request.SourceManagedDocumentId,
            request.PinnedSourceDocumentVersionId,
            request.CarryForwardFromDocumentId,
            cancellationToken);

        var document =
            new ManagedDocument
            {
                ManagedDocumentDefinitionVersionId =
                    request
                        .ManagedDocumentDefinitionVersionId,
                AssessmentId =
                    request.AssessmentId,
                CategoryId =
                    request.CategoryId,
                Title =
                    request.Title.Trim(),
                SortOrder =
                    request.SortOrder,
                BindingMode =
                    NormalizeBindingMode(
                        request.BindingMode),
                SourceManagedDocumentId =
                    request.SourceManagedDocumentId,
                PinnedSourceDocumentVersionId =
                    request.PinnedSourceDocumentVersionId,
                CarryForwardFromDocumentId =
                    request.CarryForwardFromDocumentId,
                WorkflowState =
                    ManagedDocumentWorkflowStates.Draft,
                CreatedByUserId =
                    context.UserId
            };

        db.ManagedDocuments.Add(document);

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocument",
            document.Id,
            "Created",
            null,
            ManagedDocumentWorkflowStates.Draft,
            document.Id,
            detail: new
            {
                document.AssessmentId,
                document.ManagedDocumentDefinitionVersionId,
                document.BindingMode,
                document.SourceManagedDocumentId,
                document.PinnedSourceDocumentVersionId,
                document.CarryForwardFromDocumentId
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToDocumentResult(document);
    }

    public async Task<ManagedDocumentVersionResult>
        AddVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            CreateManagedDocumentVersionRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await RequireWritableDocumentAsync(
                db,
                documentId,
                request.ExpectedConcurrencyToken,
                cancellationToken);

        await RequireGenericSystemSecurityPlanOperationAsync(
            db,
            documentId,
            cancellationToken);

        ValidateFileMetadata(
            organizationId,
            request.FileName,
            request.StorageObjectKey,
            request.ContentType,
            request.FileSizeBytes,
            request.Sha256Hash);

        var metadataJson =
            NormalizeJson(
                request.MetadataJson,
                "Document metadata");

        var previousState =
            document.WorkflowState;

        var version =
            new ManagedDocumentVersion
            {
                ManagedDocumentId =
                    document.Id,
                VersionNumber =
                    document.NextVersionNumber,
                FileName =
                    request.FileName.Trim(),
                StorageObjectKey =
                    request.StorageObjectKey.Trim(),
                ContentType =
                    request.ContentType.Trim(),
                FileSizeBytes =
                    request.FileSizeBytes,
                Sha256Hash =
                    NormalizeHash(
                        request.Sha256Hash),
                SecurityState =
                    ManagedDocumentSecurityStates
                        .Quarantined,
                MetadataJson =
                    metadataJson,
                Notes =
                    request.Notes?.Trim(),
                CreatedByUserId =
                    context.UserId
            };

        document.NextVersionNumber++;
        document.CurrentVersionId =
            version.Id;
        document.WorkflowState =
            ManagedDocumentWorkflowStates.Draft;
        document.UpdatedAtUtc =
            DateTime.UtcNow;
        document.ConcurrencyToken =
            Guid.NewGuid();

        db.ManagedDocumentVersions.Add(version);

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocumentVersion",
            version.Id,
            "UploadedToQuarantine",
            previousState,
            ManagedDocumentWorkflowStates.Draft,
            document.Id,
            version.Id,
            detail: new
            {
                version.VersionNumber,
                version.FileName,
                version.ContentType,
                version.FileSizeBytes,
                version.Sha256Hash
            });

        await SaveAsync(
            db,
            cancellationToken);

        return new ManagedDocumentVersionResult(
            document.Id,
            version.Id,
            version.VersionNumber,
            version.SecurityState,
            document.ConcurrencyToken);
    }

    public async Task<ManagedDocumentVersionResult>
        SetSecurityStateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            Guid versionId,
            SetManagedDocumentSecurityStateRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await RequireWritableDocumentAsync(
                db,
                documentId,
                request.ExpectedConcurrencyToken,
                cancellationToken);

        await RequireGenericSystemSecurityPlanOperationAsync(
            db,
            documentId,
            cancellationToken);

        if (document.CurrentVersionId != versionId)
        {
            throw Conflict(
                "Only the current pending document version may complete quarantine processing.");
        }

        var version =
            await db.ManagedDocumentVersions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == versionId &&
                        x.ManagedDocumentId ==
                            documentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Document version was not found.");

        if (version.SecurityState !=
            ManagedDocumentSecurityStates.Quarantined)
        {
            throw Conflict(
                "Only a quarantined document version may receive a security disposition.");
        }

        var targetState =
            NormalizeSecurityDisposition(
                request.SecurityState);

        version.SecurityState =
            targetState;
        version.ScanCompletedAtUtc =
            DateTime.UtcNow;
        version.ScanResultByUserId =
            context.UserId;

        if (targetState ==
            ManagedDocumentSecurityStates.Rejected)
        {
            document.WorkflowState =
                ManagedDocumentWorkflowStates.Draft;
        }

        document.UpdatedAtUtc =
            DateTime.UtcNow;
        document.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocumentVersion",
            version.Id,
            "SecurityDispositionApplied",
            ManagedDocumentSecurityStates.Quarantined,
            targetState,
            document.Id,
            version.Id);

        await SaveAsync(
            db,
            cancellationToken);

        return new ManagedDocumentVersionResult(
            document.Id,
            version.Id,
            version.VersionNumber,
            version.SecurityState,
            document.ConcurrencyToken);
    }

    public Task<ManagedDocumentResult>
        SubmitAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.Draft,
                ManagedDocumentWorkflowStates.Rejected
            },
            ManagedDocumentWorkflowStates.InReview,
            "SubmittedForReview",
            requireCleanCurrentVersion: true,
            finalize: false,
            allowSystemSecurityPlan: false,
            request.Comment,
            cancellationToken);

    public Task<ManagedDocumentResult>
        RejectAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.InReview
            },
            ManagedDocumentWorkflowStates.Rejected,
            "ReviewRejected",
            requireCleanCurrentVersion: true,
            finalize: false,
            allowSystemSecurityPlan: false,
            request.Comment,
            cancellationToken);

    public Task<ManagedDocumentResult>
        ApproveAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.InReview
            },
            ManagedDocumentWorkflowStates.Approved,
            "Approved",
            requireCleanCurrentVersion: true,
            finalize: false,
            allowSystemSecurityPlan: false,
            request.Comment,
            cancellationToken);

    public Task<ManagedDocumentResult>
        FinalizeAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.Approved
            },
            ManagedDocumentWorkflowStates.Finalized,
            "Finalized",
            requireCleanCurrentVersion: true,
            finalize: true,
            allowSystemSecurityPlan: false,
            request.Comment,
            cancellationToken);

    internal Task<ManagedDocumentResult>
        SubmitAssessmentSystemSecurityPlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.Draft,
                ManagedDocumentWorkflowStates.Rejected
            },
            ManagedDocumentWorkflowStates.InReview,
            "SubmittedForReview",
            requireCleanCurrentVersion: true,
            finalize: false,
            allowSystemSecurityPlan: true,
            request.Comment,
            cancellationToken);

    internal Task<ManagedDocumentResult>
        RejectAssessmentSystemSecurityPlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.InReview
            },
            ManagedDocumentWorkflowStates.Rejected,
            "ReviewRejected",
            requireCleanCurrentVersion: true,
            finalize: false,
            allowSystemSecurityPlan: true,
            request.Comment,
            cancellationToken);

    internal Task<ManagedDocumentResult>
        ApproveAssessmentSystemSecurityPlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.InReview
            },
            ManagedDocumentWorkflowStates.Approved,
            "Approved",
            requireCleanCurrentVersion: true,
            finalize: false,
            allowSystemSecurityPlan: true,
            request.Comment,
            cancellationToken);

    internal Task<ManagedDocumentResult>
        FinalizeAssessmentSystemSecurityPlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentWorkflowRequest request,
            CancellationToken cancellationToken = default) =>
        TransitionAsync(
            db,
            organizationId,
            documentId,
            request.ExpectedConcurrencyToken,
            new[]
            {
                ManagedDocumentWorkflowStates.Approved
            },
            ManagedDocumentWorkflowStates.Finalized,
            "Finalized",
            requireCleanCurrentVersion: true,
            finalize: true,
            allowSystemSecurityPlan: true,
            request.Comment,
            cancellationToken);

    public async Task<ManagedDocumentResult>
        SetArchiveStateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            ManagedDocumentArchiveRequest request,
            bool archive,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await db.ManagedDocuments
                .SingleOrDefaultAsync(
                    x => x.Id == documentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Managed document was not found.");

        await RequireGenericSystemSecurityPlanOperationAsync(
            db,
            documentId,
            cancellationToken);

        RequireConcurrency(
            document.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (document.IsArchived == archive)
        {
            return ToDocumentResult(document);
        }

        document.IsArchived =
            archive;
        document.ArchivedAtUtc =
            archive
                ? DateTime.UtcNow
                : null;
        document.ArchivedByUserId =
            archive
                ? context.UserId
                : null;
        document.UpdatedAtUtc =
            DateTime.UtcNow;
        document.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocument",
            document.Id,
            archive
                ? "Archived"
                : "Restored",
            null,
            null,
            document.Id);

        await SaveAsync(
            db,
            cancellationToken);

        return ToDocumentResult(document);
    }

    public async Task<Guid>
        CreateMappingAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            CreateManagedDocumentMappingRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await RequireWritableDocumentAsync(
                db,
                documentId,
                request.ExpectedConcurrencyToken,
                cancellationToken);

        await RequireGenericSystemSecurityPlanOperationAsync(
            db,
            documentId,
            cancellationToken);

        RequireText(
            request.TargetType,
            "Mapping target type is required.");

        RequireText(
            request.RelationshipType,
            "Mapping relationship type is required.");

        ValidatePageRange(
            request.PageStart,
            request.PageEnd);

        if (request.ManagedDocumentVersionId.HasValue)
        {
            var versionExists =
                await db.ManagedDocumentVersions
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                request
                                    .ManagedDocumentVersionId
                                    .Value &&
                            x.ManagedDocumentId ==
                                documentId,
                        cancellationToken);

            if (!versionExists)
            {
                throw NotFound(
                    "Mapped document version was not found.");
            }
        }

        var mapping =
            new ManagedDocumentMapping
            {
                ManagedDocumentId =
                    documentId,
                ManagedDocumentVersionId =
                    request.ManagedDocumentVersionId,
                TargetType =
                    request.TargetType.Trim(),
                TargetId =
                    request.TargetId,
                TargetStableKey =
                    request.TargetStableKey?.Trim(),
                RelationshipType =
                    request.RelationshipType.Trim(),
                PageStart =
                    request.PageStart,
                PageEnd =
                    request.PageEnd,
                SectionAnchor =
                    request.SectionAnchor?.Trim(),
                Notes =
                    request.Notes?.Trim(),
                SortOrder =
                    request.SortOrder,
                CreatedByUserId =
                    context.UserId
            };

        document.UpdatedAtUtc =
            DateTime.UtcNow;
        document.ConcurrencyToken =
            Guid.NewGuid();

        db.ManagedDocumentMappings
            .Add(mapping);

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocumentMapping",
            mapping.Id,
            "Created",
            null,
            null,
            documentId,
            request.ManagedDocumentVersionId,
            detail: new
            {
                mapping.TargetType,
                mapping.TargetId,
                mapping.RelationshipType
            });

        await SaveAsync(
            db,
            cancellationToken);

        return mapping.Id;
    }

    public async Task<Guid>
        CreateFrameworkSourceLinkAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateFrameworkSourceDocumentLinkRequest request,
            CancellationToken cancellationToken = default)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        RequireText(
            request.SourceRole,
            "Framework source role is required.");

        ValidatePageRange(
            request.PageStart,
            request.PageEnd);

        var source =
            await (
                from version in
                    db.ManagedDocumentVersions
                        .AsNoTracking()
                join document in
                    db.ManagedDocuments
                        .AsNoTracking()
                    on version.ManagedDocumentId
                    equals document.Id
                join definitionVersion in
                    db.ManagedDocumentDefinitionVersions
                        .AsNoTracking()
                    on document
                        .ManagedDocumentDefinitionVersionId
                    equals definitionVersion.Id
                where
                    version.Id ==
                        request.ManagedDocumentVersionId
                select new
                {
                    Version = version,
                    Document = document,
                    DefinitionVersion =
                        definitionVersion
                })
                .SingleOrDefaultAsync(
                    cancellationToken)
                ?? throw NotFound(
                    "Framework source document version was not found.");

        if (source.Document.IsArchived)
        {
            throw Conflict(
                "An archived document cannot be linked as a framework source.");
        }

        if (!source.Document.IsFinalized ||
            source.Document.CurrentVersionId !=
                source.Version.Id)
        {
            throw Conflict(
                "Framework source documents must reference the finalized current document version.");
        }

        if (source.Version.SecurityState !=
            ManagedDocumentSecurityStates.Clean)
        {
            throw Conflict(
                "Framework source documents must pass quarantine scanning before they may be linked.");
        }

        if (!string.Equals(
                source.DefinitionVersion.DocumentTypeKey,
                ManagedDocumentTypes.FrameworkSource,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "The selected document is not a FrameworkSource document type.");
        }

        var link =
            new FrameworkSourceDocumentLink
            {
                FrameworkVersionId =
                    request.FrameworkVersionId,
                ManagedDocumentVersionId =
                    request.ManagedDocumentVersionId,
                SourceRole =
                    request.SourceRole.Trim(),
                FrameworkNodeId =
                    request.FrameworkNodeId,
                PageStart =
                    request.PageStart,
                PageEnd =
                    request.PageEnd,
                SectionAnchor =
                    request.SectionAnchor?.Trim(),
                IsPrimary =
                    request.IsPrimary,
                CreatedByUserId =
                    context.UserId
            };

        db.FrameworkSourceDocumentLinks
            .Add(link);

        AddAudit(
            db,
            context,
            organizationId,
            "FrameworkSourceDocumentLink",
            link.Id,
            "Created",
            null,
            null,
            source.Document.Id,
            source.Version.Id,
            detail: new
            {
                link.FrameworkVersionId,
                link.FrameworkNodeId,
                link.SourceRole,
                link.PageStart,
                link.PageEnd,
                link.SectionAnchor
            });

        await SaveAsync(
            db,
            cancellationToken);

        return link.Id;
    }
    // STEP238FD_BRIDGE_AWARE_FRAMEWORK_SOURCE_DOCUMENT
    public async Task<FrameworkSourceDocumentResult>
        ResolveFrameworkSourceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            string sourceRole,
            Guid? frameworkNodeId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        RequireText(
            sourceRole,
            "Framework source role is required.");

        var assessment =
            await db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
            ??
            throw NotFound(
                "Assessment was not found.");

        if (
            !assessment.FrameworkId.HasValue ||
            !assessment.FrameworkVersionId.HasValue
        )
        {
            throw Conflict(
                "The assessment does not have a pinned Framework and Framework Version.");
        }

        var frameworkId =
            assessment.FrameworkId.Value;

        var targetFrameworkVersionId =
            assessment.FrameworkVersionId.Value;

        var compatibleFrameworkVersionIds =
            await Arty.Api.Data.Tenant.Frameworks.Reconciliation
                .FrameworkVersionSemanticResolver
                .ResolveMappingSourceVersionIdsAsync(
                    db,
                    frameworkId,
                    targetFrameworkVersionId,
                    cancellationToken);

        Guid? requestedLogicalNodeId =
            null;

        if (frameworkNodeId.HasValue)
        {
            requestedLogicalNodeId =
                await db.FrameworkNodes
                    .AsNoTracking()
                    .Where(
                        node =>
                            node.Id ==
                                frameworkNodeId.Value &&
                            node.FrameworkVersionId ==
                                targetFrameworkVersionId)
                    .Select(
                        node =>
                            (Guid?)
                            node.LogicalNodeId)
                    .SingleOrDefaultAsync(
                        cancellationToken);

            if (!requestedLogicalNodeId.HasValue)
            {
                throw Conflict(
                    "The requested Framework Node does not belong to the Assessment's pinned Framework Version.");
            }
        }

        FrameworkSourceDocumentLink? link =
            null;

        foreach (
            var resolutionVersionId
            in compatibleFrameworkVersionIds)
        {
            Guid? resolutionNodeId =
                null;

            if (requestedLogicalNodeId.HasValue)
            {
                resolutionNodeId =
                    await db.FrameworkNodes
                        .AsNoTracking()
                        .Where(
                            node =>
                                node.FrameworkVersionId ==
                                    resolutionVersionId &&
                                node.LogicalNodeId ==
                                    requestedLogicalNodeId.Value)
                        .Select(
                            node =>
                                (Guid?)
                                node.Id)
                        .SingleOrDefaultAsync(
                            cancellationToken);

                if (!resolutionNodeId.HasValue)
                {
                    /*
                     * A persisted semantic bridge must resolve stable
                     * logical identity. Missing identity fails this
                     * candidate source version closed and proceeds only
                     * to another explicitly validated compatible source.
                     */
                    continue;
                }
            }

            var query =
                db.FrameworkSourceDocumentLinks
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.FrameworkVersionId ==
                                resolutionVersionId &&
                            value.SourceRole ==
                                sourceRole);

            if (resolutionNodeId.HasValue)
            {
                query =
                    query.Where(
                        value =>
                            value.FrameworkNodeId ==
                                resolutionNodeId.Value ||
                            value.FrameworkNodeId ==
                                null);
            }
            else
            {
                query =
                    query.Where(
                        value =>
                            value.FrameworkNodeId ==
                                null);
            }

            link =
                await query
                    .OrderByDescending(
                        value =>
                            resolutionNodeId.HasValue &&
                            value.FrameworkNodeId ==
                                resolutionNodeId.Value)
                    .ThenByDescending(
                        value =>
                            value.IsPrimary)
                    .ThenBy(
                        value =>
                            value.PageStart)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (link is not null)
            {
                break;
            }
        }

        if (link is null)
        {
            throw NotFound(
                "No source document is mapped to the selected Assessment Framework Version, semantic source version, and source role.");
        }

        var source =
            await (
                from version in
                    db.ManagedDocumentVersions
                        .AsNoTracking()
                join document in
                    db.ManagedDocuments
                        .AsNoTracking()
                    on version.ManagedDocumentId
                    equals document.Id
                where
                    version.Id ==
                        link.ManagedDocumentVersionId &&
                    version.SecurityState ==
                        ManagedDocumentSecurityStates
                            .Clean &&
                    document.IsFinalized &&
                    !document.IsArchived
                select new
                {
                    Version = version,
                    Document = document
                })
                .SingleOrDefaultAsync(
                    cancellationToken)
            ??
            throw NotFound(
                "The mapped Framework source document is no longer available.");

        /*
         * Preserve provenance: FrameworkVersionId and FrameworkNodeId
         * identify the exact source-document link actually resolved.
         * They are not rewritten to the target Assessment version.
         */
        return new FrameworkSourceDocumentResult(
            link.FrameworkVersionId,
            source.Document.Id,
            source.Version.Id,
            link.SourceRole,
            link.FrameworkNodeId,
            source.Version.FileName,
            source.Version.ContentType,
            source.Version.FileSizeBytes,
            source.Version.Sha256Hash,
            source.Version.StorageObjectKey,
            link.PageStart,
            link.PageEnd,
            link.SectionAnchor);
    }
public async Task<ManagedDocumentExportResult>
        GetExportDescriptorAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            Guid versionId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireGenericSystemSecurityPlanOperationAsync(
            db,
            documentId,
            cancellationToken);

        var result =
            await (
                from version in
                    db.ManagedDocumentVersions
                        .AsNoTracking()
                join document in
                    db.ManagedDocuments
                        .AsNoTracking()
                    on version.ManagedDocumentId
                    equals document.Id
                where
                    document.Id == documentId &&
                    version.Id == versionId &&
                    version.SecurityState ==
                        ManagedDocumentSecurityStates
                            .Clean &&
                    !document.IsArchived
                select new
                {
                    Version = version,
                    Document = document
                })
                .SingleOrDefaultAsync(
                    cancellationToken)
                ?? throw NotFound(
                    "The requested clean document version is not available for export.");

        return new ManagedDocumentExportResult(
            result.Document.Id,
            result.Version.Id,
            result.Version.FileName,
            result.Version.ContentType,
            result.Version.FileSizeBytes,
            result.Version.Sha256Hash,
            result.Version.StorageObjectKey);
    }

    private async Task<ManagedDocumentResult>
        TransitionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid documentId,
            Guid expectedConcurrencyToken,
            IReadOnlyCollection<string> allowedStates,
            string targetState,
            string action,
            bool requireCleanCurrentVersion,
            bool finalize,
            bool allowSystemSecurityPlan,
            string? comment,
            CancellationToken cancellationToken)
    {
        var context =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var document =
            await db.ManagedDocuments
                .SingleOrDefaultAsync(
                    x => x.Id == documentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Managed document was not found.");

        RequireNotArchived(
            document.IsArchived,
            "Managed document");

        if (document.IsFinalized)
        {
            throw Conflict(
                "Finalized documents are immutable.");
        }

        RequireConcurrency(
            document.ConcurrencyToken,
            expectedConcurrencyToken);

        if (!allowedStates.Contains(
                document.WorkflowState,
                StringComparer.Ordinal))
        {
            throw Conflict(
                $"Document cannot transition from '{document.WorkflowState}' to '{targetState}'.");
        }

        ManagedDocumentVersion? currentVersion =
            null;

        ManagedDocumentContentRevision?
            currentContentRevision =
                null;

        if (requireCleanCurrentVersion)
        {
            if (
                !document.CurrentVersionId.HasValue &&
                !document.CurrentContentRevisionId.HasValue)
            {
                throw Conflict(
                    "The document does not have a current governed file version or editable content revision.");
            }

            if (document.CurrentVersionId.HasValue)
            {
                currentVersion =
                    await db.ManagedDocumentVersions
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id ==
                                    document.CurrentVersionId
                                        .Value &&
                                x.ManagedDocumentId ==
                                    document.Id,
                            cancellationToken)
                        ?? throw Conflict(
                            "The current document version is invalid.");

                if (
                    currentVersion.SecurityState !=
                        ManagedDocumentSecurityStates.Clean)
                {
                    throw Conflict(
                        "Only a clean document file version may enter the review or approval workflow.");
                }
            }

            if (
                document.CurrentContentRevisionId
                    .HasValue)
            {
                currentContentRevision =
                    await db.ManagedDocumentContentRevisions
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id ==
                                    document
                                        .CurrentContentRevisionId
                                        .Value &&
                                x.ManagedDocumentId ==
                                    document.Id,
                            cancellationToken)
                        ?? throw Conflict(
                            "The current document content revision is invalid.");
            }
        }

        if (
            targetState ==
                ManagedDocumentWorkflowStates.InReview)
        {
            var now =
                DateTime.UtcNow;

            var activeEditLeaseExists =
                await db.ManagedDocumentEditLeases
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.ManagedDocumentId ==
                                document.Id &&
                            !x.ReleasedAtUtc.HasValue &&
                            x.ExpiresAtUtc > now,
                        cancellationToken);

            if (activeEditLeaseExists)
            {
                throw Conflict(
                    "Release the active document edit lease before submitting the document for review.");
            }

            document.ReviewDocumentVersionId =
                currentVersion?.Id;

            document.ReviewContentRevisionId =
                currentContentRevision?.Id;
        }

        if (
            targetState ==
                ManagedDocumentWorkflowStates.Approved ||
            targetState ==
                ManagedDocumentWorkflowStates.Finalized)
        {
            if (
                document.ReviewDocumentVersionId !=
                    currentVersion?.Id ||
                document.ReviewContentRevisionId !=
                    currentContentRevision?.Id)
            {
                throw Conflict(
                    "The document content changed after review began. Return the document to Draft or Rejected and submit it again.");
            }
        }

        var previousState =
            document.WorkflowState;

        document.WorkflowState =
            targetState;
        document.UpdatedAtUtc =
            DateTime.UtcNow;
        document.ConcurrencyToken =
            Guid.NewGuid();

        if (finalize)
        {
            document.IsFinalized =
                true;

            document.FinalizedAtUtc =
                DateTime.UtcNow;

            document.FinalizedByUserId =
                context.UserId;

            document.FinalizedDocumentVersionId =
                document.ReviewDocumentVersionId;

            document.FinalizedContentRevisionId =
                document.ReviewContentRevisionId;
        }

        AddAudit(
            db,
            context,
            organizationId,
            "ManagedDocument",
            document.Id,
            action,
            previousState,
            targetState,
            document.Id,
            currentVersion?.Id,
            detail: string.IsNullOrWhiteSpace(
                comment)
                ? null
                : new
                {
                    Comment = comment.Trim()
                });

        await SaveAsync(
            db,
            cancellationToken);

        return ToDocumentResult(document);
    }

    private static async Task
        RequireGenericSystemSecurityPlanOperationAsync(
            TenantDbContext db,
            Guid documentId,
            CancellationToken cancellationToken)
    {
        var isSystemSecurityPlan =
            await (
                from document in
                    db.ManagedDocuments
                        .AsNoTracking()
                join definitionVersion in
                    db.ManagedDocumentDefinitionVersions
                        .AsNoTracking()
                    on document
                        .ManagedDocumentDefinitionVersionId
                    equals definitionVersion.Id
                where
                    document.Id == documentId &&
                    definitionVersion.DocumentTypeKey ==
                        ManagedDocumentTypes
                            .SystemSecurityPlan
                select document.Id)
                .AnyAsync(
                    cancellationToken);

        if (isSystemSecurityPlan)
        {
            throw Forbidden(
                "System Security Plan documents must use the dedicated Assessment SSP API.");
        }
    }

    private async Task<ManagedDocument>
        RequireWritableDocumentAsync(
            TenantDbContext db,
            Guid documentId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken)
    {
        var document =
            await db.ManagedDocuments
                .SingleOrDefaultAsync(
                    x => x.Id == documentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Managed document was not found.");

        RequireNotArchived(
            document.IsArchived,
            "Managed document");

        if (document.IsFinalized)
        {
            throw Conflict(
                "Finalized documents are immutable.");
        }

        RequireConcurrency(
            document.ConcurrencyToken,
            expectedConcurrencyToken);

        return document;
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var context =
            await _currentSecurityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (context is null)
        {
            throw Forbidden(
                "An active security context is required.");
        }

        if (context.TargetOrganizationId !=
            organizationId)
        {
            throw Forbidden(
                "The requested organization does not match the active target organization.");
        }

        return context;
    }

    private static Guid?
        ResolveOwnerOrganizationId(
            ActiveSecurityContext context,
            Guid targetOrganizationId,
            string scope)
    {
        if (scope ==
            ManagedDocumentScopes.Organization)
        {
            return targetOrganizationId;
        }

        if (scope ==
            ManagedDocumentScopes.Provider)
        {
            if (context.AccessPath !=
                    AccessPath.ProviderDelegated ||
                !context.ActorOrganizationId
                    .HasValue)
            {
                throw Forbidden(
                    "Provider-owned document configuration requires an active provider delegated context.");
            }

            return context.ActorOrganizationId.Value;
        }

        throw Forbidden(
            "Arty-owned baseline document configuration may only be created through the internal platform baseline process.");
    }

    private static async Task
        ValidateBindingAsync(
            TenantDbContext db,
            string bindingMode,
            Guid? sourceDocumentId,
            Guid? pinnedSourceVersionId,
            Guid? carryForwardFromDocumentId,
            CancellationToken cancellationToken)
    {
        var normalizedMode =
            NormalizeBindingMode(bindingMode);

        if (normalizedMode ==
            ManagedDocumentBindingModes.Independent)
        {
            if (sourceDocumentId.HasValue ||
                pinnedSourceVersionId.HasValue)
            {
                throw BadRequest(
                    "Independent documents cannot specify a source document or pinned source version.");
            }
        }

        if (normalizedMode ==
            ManagedDocumentBindingModes.Live)
        {
            if (!sourceDocumentId.HasValue)
            {
                throw BadRequest(
                    "Live document bindings require a source document.");
            }

            if (pinnedSourceVersionId.HasValue)
            {
                throw BadRequest(
                    "Live document bindings cannot specify a pinned source version.");
            }
        }

        if (normalizedMode ==
            ManagedDocumentBindingModes.Pinned)
        {
            if (!sourceDocumentId.HasValue ||
                !pinnedSourceVersionId.HasValue)
            {
                throw BadRequest(
                    "Pinned document bindings require both a source document and an exact source document version.");
            }
        }

        if (sourceDocumentId.HasValue)
        {
            var sourceExists =
                await db.ManagedDocuments
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                sourceDocumentId.Value &&
                            !x.IsArchived,
                        cancellationToken);

            if (!sourceExists)
            {
                throw NotFound(
                    "Source managed document was not found.");
            }
        }

        if (pinnedSourceVersionId.HasValue)
        {
            var pinnedVersionExists =
                await db.ManagedDocumentVersions
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                pinnedSourceVersionId.Value &&
                            x.ManagedDocumentId ==
                                sourceDocumentId,
                        cancellationToken);

            if (!pinnedVersionExists)
            {
                throw NotFound(
                    "Pinned source document version was not found.");
            }
        }

        if (carryForwardFromDocumentId.HasValue)
        {
            var carryForwardExists =
                await db.ManagedDocuments
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                carryForwardFromDocumentId
                                    .Value,
                        cancellationToken);

            if (!carryForwardExists)
            {
                throw NotFound(
                    "Carry-forward source document was not found.");
            }
        }
    }

    private static async Task
        ValidateStackItemsAsync(
            TenantDbContext db,
            IReadOnlyList<DocumentationStackItemRequest>
                items,
            CancellationToken cancellationToken)
    {
        if (items is null ||
            items.Count == 0)
        {
            throw BadRequest(
                "A documentation stack must contain at least one document definition.");
        }

        if (items.Any(x => x.SortOrder < 0))
        {
            throw BadRequest(
                "Documentation stack item sort order cannot be negative.");
        }

        if (items
                .Select(x => x.SortOrder)
                .Distinct()
                .Count() != items.Count)
        {
            throw BadRequest(
                "Documentation stack item sort orders must be unique within a version.");
        }

        var definitionVersionIds =
            items
                .Select(
                    x =>
                        x.ManagedDocumentDefinitionVersionId)
                .Distinct()
                .ToArray();

        var publishedCount =
            await db.ManagedDocumentDefinitionVersions
                .AsNoTracking()
                .CountAsync(
                    x =>
                        definitionVersionIds.Contains(
                            x.Id) &&
                        x.State ==
                            ManagedDocumentDefinitionStates
                                .Published,
                    cancellationToken);

        if (publishedCount !=
            definitionVersionIds.Length)
        {
            throw Conflict(
                "Every documentation stack item must reference a published document definition version.");
        }
    }

    private static void AddStackItems(
        TenantDbContext db,
        Guid versionId,
        IReadOnlyList<DocumentationStackItemRequest>
            items)
    {
        foreach (var item in
                 items.OrderBy(x => x.SortOrder))
        {
            db.DocumentationStackTemplateItems.Add(
                new DocumentationStackTemplateItem
                {
                    DocumentationStackTemplateVersionId =
                        versionId,
                    ManagedDocumentDefinitionVersionId =
                        item
                            .ManagedDocumentDefinitionVersionId,
                    SortOrder =
                        item.SortOrder,
                    IsRequired =
                        item.IsRequired,
                    DisplayNameOverride =
                        item.DisplayNameOverride?.Trim()
                });
        }
    }

    private static void ValidateFileMetadata(
        Guid organizationId,
        string fileName,
        string storageObjectKey,
        string contentType,
        long fileSizeBytes,
        string sha256Hash)
    {
        RequireText(
            fileName,
            "File name is required.");

        RequireText(
            storageObjectKey,
            "Storage object key is required.");

        RequireText(
            contentType,
            "Content type is required.");

        if (fileSizeBytes <= 0)
        {
            throw BadRequest(
                "Document file size must be greater than zero.");
        }

        NormalizeHash(sha256Hash);

        var expectedPrefix =
            $"organizations/{organizationId:D}/documents/";

        if (!storageObjectKey.StartsWith(
                expectedPrefix,
                StringComparison.Ordinal))
        {
            throw BadRequest(
                $"Document storage object keys must remain inside the target organization storage namespace '{expectedPrefix}'.");
        }

        if (storageObjectKey.Contains(
                "..",
                StringComparison.Ordinal) ||
            storageObjectKey.Contains(
                "\\",
                StringComparison.Ordinal))
        {
            throw BadRequest(
                "Document storage object key contains an invalid path sequence.");
        }
    }

    private static void ValidateTemplateMetadata(
        Guid organizationId,
        string? storageObjectKey,
        long? fileSizeBytes,
        string? sha256Hash)
    {
        if (string.IsNullOrWhiteSpace(
                storageObjectKey))
        {
            if (fileSizeBytes.HasValue ||
                !string.IsNullOrWhiteSpace(
                    sha256Hash))
            {
                throw BadRequest(
                    "Template file metadata requires a template storage object key.");
            }

            return;
        }

        var expectedPrefix =
            $"organizations/{organizationId:D}/documents/";

        if (!storageObjectKey.StartsWith(
                expectedPrefix,
                StringComparison.Ordinal))
        {
            throw BadRequest(
                "Template storage object key is outside the target organization storage namespace.");
        }

        if (!fileSizeBytes.HasValue ||
            fileSizeBytes.Value <= 0)
        {
            throw BadRequest(
                "Template file size must be greater than zero.");
        }

        NormalizeHash(
            sha256Hash
            ?? string.Empty);
    }

    private static string NormalizeSecurityDisposition(
        string value)
    {
        if (string.Equals(
                value,
                ManagedDocumentSecurityStates.Clean,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentSecurityStates.Clean;
        }

        if (string.Equals(
                value,
                ManagedDocumentSecurityStates.Rejected,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentSecurityStates.Rejected;
        }

        throw BadRequest(
            "Security disposition must be Clean or Rejected.");
    }

    private static string NormalizeBindingMode(
        string value)
    {
        if (string.Equals(
                value,
                ManagedDocumentBindingModes.Independent,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentBindingModes.Independent;
        }

        if (string.Equals(
                value,
                ManagedDocumentBindingModes.Live,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentBindingModes.Live;
        }

        if (string.Equals(
                value,
                ManagedDocumentBindingModes.Pinned,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentBindingModes.Pinned;
        }

        throw BadRequest(
            "Document binding mode must be Independent, Live, or Pinned.");
    }

    private static string NormalizeScope(
        string value)
    {
        if (string.Equals(
                value,
                ManagedDocumentScopes.Organization,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentScopes.Organization;
        }

        if (string.Equals(
                value,
                ManagedDocumentScopes.Provider,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentScopes.Provider;
        }

        if (string.Equals(
                value,
                ManagedDocumentScopes.Arty,
                StringComparison.OrdinalIgnoreCase))
        {
            return ManagedDocumentScopes.Arty;
        }

        throw BadRequest(
            "Document configuration scope must be Arty, Provider, or Organization.");
    }

    private static string NormalizeStableKey(
        string value)
    {
        RequireText(
            value,
            "Stable key is required.");

        var normalized =
            value.Trim().ToLowerInvariant();

        if (normalized.Length > 200)
        {
            throw BadRequest(
                "Stable key cannot exceed 200 characters.");
        }

        return normalized;
    }

    private static string NormalizeOptionalKey(
        string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToLowerInvariant();

    private static string NormalizeHash(
        string value)
    {
        RequireText(
            value,
            "SHA-256 hash is required.");

        var normalized =
            value.Trim().ToLowerInvariant();

        if (normalized.Length != 64 ||
            normalized.Any(
                x =>
                    !Uri.IsHexDigit(x)))
        {
            throw BadRequest(
                "SHA-256 hash must contain exactly 64 hexadecimal characters.");
        }

        return normalized;
    }

    private static string? NormalizeOptionalHash(
        string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : NormalizeHash(value);

    private static string? NormalizeJson(
        string? value,
        string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        try
        {
            using var document =
                JsonDocument.Parse(value);

            return JsonSerializer.Serialize(
                document.RootElement);
        }
        catch (JsonException)
        {
            throw BadRequest(
                $"{fieldName} must contain valid JSON.");
        }
    }

    private static void ValidatePageRange(
        int? pageStart,
        int? pageEnd)
    {
        if (pageStart.HasValue &&
            pageStart.Value <= 0)
        {
            throw BadRequest(
                "Page start must be greater than zero.");
        }

        if (pageEnd.HasValue &&
            pageEnd.Value <= 0)
        {
            throw BadRequest(
                "Page end must be greater than zero.");
        }

        if (pageStart.HasValue &&
            pageEnd.HasValue &&
            pageEnd.Value < pageStart.Value)
        {
            throw BadRequest(
                "Page end cannot be before page start.");
        }
    }

    private static void RequireText(
        string? value,
        string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw BadRequest(message);
        }
    }

    private static void RequireTarget(
        Guid actual,
        Guid expected)
    {
        if (actual != expected)
        {
            throw Forbidden(
                "The requested resource does not belong to the active target organization.");
        }
    }

    private static void RequireNotArchived(
        bool isArchived,
        string entityName)
    {
        if (isArchived)
        {
            throw Conflict(
                $"{entityName} is archived.");
        }
    }

    private static void RequireConcurrency(
        Guid actual,
        Guid expected)
    {
        if (actual != expected)
        {
            throw Conflict(
                "The resource changed after it was loaded. Refresh the resource and retry the operation.");
        }
    }

    private static ManagedDocumentResult
        ToDocumentResult(
            ManagedDocument document) =>
        new(
            document.Id,
            document.CurrentVersionId,
            document.WorkflowState,
            document.IsFinalized,
            document.IsArchived,
            document.ConcurrencyToken);

    private static void AddAudit(
        TenantDbContext db,
        ActiveSecurityContext context,
        Guid organizationId,
        string entityType,
        Guid entityId,
        string action,
        string? fromState,
        string? toState,
        Guid? managedDocumentId = null,
        Guid? managedDocumentVersionId = null,
        object? detail = null)
    {
        db.ManagedDocumentRegistryAuditEvents.Add(
            new ManagedDocumentRegistryAuditEvent
            {
                EntityType =
                    entityType,
                EntityId =
                    entityId,
                ManagedDocumentId =
                    managedDocumentId,
                ManagedDocumentVersionId =
                    managedDocumentVersionId,
                Action =
                    action,
                FromState =
                    fromState,
                ToState =
                    toState,
                DetailJson =
                    detail is null
                        ? null
                        : JsonSerializer.Serialize(
                            detail),
                ActorUserId =
                    context.UserId,
                ActorOrganizationId =
                    context.ActorOrganizationId,
                TargetOrganizationId =
                    organizationId,
                AccessPath =
                    context.AccessPath.ToString(),
                AccessGrantId =
                    context.AccessGrantId
            });
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict(
                "The resource changed concurrently. Refresh the resource and retry the operation.");
        }
        catch (DbUpdateException)
        {
            throw Conflict(
                "The document registry change conflicts with an existing persisted record.");
        }
    }

    private static ManagedDocumentRegistryException
        BadRequest(
            string message) =>
        new(400, message);

    private static ManagedDocumentRegistryException
        Forbidden(
            string message) =>
        new(403, message);

    private static ManagedDocumentRegistryException
        NotFound(
            string message) =>
        new(404, message);

    private static ManagedDocumentRegistryException
        Conflict(
            string message) =>
        new(409, message);
}