using System.Text.Json;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Execution;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Ssp;

public sealed partial class
    AssessmentSystemSecurityPlanTenantService
{
    private readonly ICurrentSecurityContext
        _currentSecurityContext;

    private readonly AssessmentExecutionTenantService
        _assessmentExecution;

    private readonly ManagedDocumentEditingTenantService
        _documentEditing;

    private readonly ManagedDocumentRegistryTenantService
        _documentRegistry;

    public AssessmentSystemSecurityPlanTenantService(
        ICurrentSecurityContext currentSecurityContext,
        AssessmentExecutionTenantService
            assessmentExecution,
        ManagedDocumentEditingTenantService
            documentEditing,
        ManagedDocumentRegistryTenantService
            documentRegistry)
    {
        _currentSecurityContext =
            currentSecurityContext ??
            throw new ArgumentNullException(
                nameof(currentSecurityContext));

        _assessmentExecution =
            assessmentExecution ??
            throw new ArgumentNullException(
                nameof(assessmentExecution));

        _documentEditing =
            documentEditing ??
            throw new ArgumentNullException(
                nameof(documentEditing));

        _documentRegistry =
            documentRegistry ??
            throw new ArgumentNullException(
                nameof(documentRegistry));
    }

    public async Task<AssessmentSystemSecurityPlanResult>
        GetAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        await RequireContextAsync(
            organizationId,
            assessmentId,
            cancellationToken);

        var assessment =
            await db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.assessment.not_found",
                    "Assessment was not found.");

        var ssp =
            await db.AssessmentSystemSecurityPlans
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.not_found",
                    "The Assessment does not have a System Security Plan.");

        RequireTarget(
            ssp.TargetOrganizationId,
            organizationId);

        var document =
            await db.ManagedDocuments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            ssp.ManagedDocumentId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
                ?? throw Conflict(
                    "ssp.document.invalid",
                    "The SSP Managed Document binding is invalid.");

        if (document.IsArchived)
        {
            throw Conflict(
                "ssp.document.archived",
                "The SSP Managed Document is archived.");
        }

        var revision =
            await GetCurrentRevisionAsync(
                db,
                document,
                cancellationToken);

        return ToResult(
            ssp,
            assessment.ConcurrencyToken,
            document,
            revision);
    }

    public async Task<AssessmentSystemSecurityPlanResult>
        InitializeAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            InitializeAssessmentSystemSecurityPlanRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        RequireGuid(
            request.ManagedDocumentDefinitionVersionId,
            "ssp.definition_version.required",
            "A System Security Plan definition version is required.");

        RequireGuid(
            request.GenerationId,
            "ssp.generation_id.required",
            "A non-empty SSP generation identifier is required.");

        RequireGuid(
            request.ExpectedAssessmentConcurrencyToken,
            "ssp.assessment_concurrency.required",
            "The expected Assessment concurrency token is required.");

        var context =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var assessment =
            await db.Assessments
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.assessment.not_found",
                    "Assessment was not found.");

        var existing =
            await db.AssessmentSystemSecurityPlans
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken);

        if (existing is not null)
        {
            RequireTarget(
                existing.TargetOrganizationId,
                organizationId);

            if (
                existing
                    .ManagedDocumentDefinitionVersionId !=
                request
                    .ManagedDocumentDefinitionVersionId
            )
            {
                throw Conflict(
                    "ssp.already_initialized",
                    "The Assessment already has an SSP bound to a different definition version.");
            }

            var existingDocument =
                await db.ManagedDocuments
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                existing.ManagedDocumentId &&
                            x.AssessmentId ==
                                assessmentId,
                        cancellationToken)
                    ?? throw Conflict(
                        "ssp.document.invalid",
                        "The existing SSP Managed Document binding is invalid.");

            if (
                existing
                    .LastGeneratedContentRevisionId
                    .HasValue &&
                existingDocument
                    .CurrentContentRevisionId ==
                existing
                    .LastGeneratedContentRevisionId
            )
            {
                var existingRevision =
                    await db
                        .ManagedDocumentContentRevisions
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id ==
                                    existing
                                        .LastGeneratedContentRevisionId
                                        .Value &&
                                x.ManagedDocumentId ==
                                    existingDocument.Id,
                            cancellationToken);

                if (
                    existingRevision is not null &&
                    existingRevision.ClientSaveId ==
                        request.GenerationId
                )
                {
                    return ToResult(
                        existing,
                        assessment.ConcurrencyToken,
                        existingDocument,
                        existingRevision);
                }
            }

            throw Conflict(
                "ssp.already_initialized",
                "The Assessment already has a System Security Plan.");
        }

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "ssp.assessment.finalized",
                "A finalized Assessment cannot initialize a System Security Plan.");
        }

        RequireConcurrency(
            assessment.ConcurrencyToken,
            request.ExpectedAssessmentConcurrencyToken,
            "ssp.assessment.concurrency_conflict",
            "The Assessment changed since it was loaded.");

        var validatedDefinition =
            await RequireDefinitionVersionAsync(
                db,
                organizationId,
                request
                    .ManagedDocumentDefinitionVersionId,
                cancellationToken);

        var workspace =
            await _assessmentExecution
                .GetWorkspaceAsync(
                    db,
                    organizationId,
                    assessmentId,
                    cancellationToken);

        var title =
            NormalizeTitle(
                request.Title,
                validatedDefinition.Version.Name);

        var maxSortOrder =
            (
                await db.ManagedDocuments
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.AssessmentId ==
                                assessmentId &&
                            !x.IsArchived)
                    .Select(
                        x =>
                            (int?)x.SortOrder)
                    .MaxAsync(
                        cancellationToken)
            ) ?? 0;

        if (maxSortOrder == int.MaxValue)
        {
            throw Conflict(
                "ssp.document.sort_order_exhausted",
                "The Assessment document sort order cannot be incremented.");
        }

        var now =
            DateTime.UtcNow;

        var document =
            new ManagedDocument
            {
                ManagedDocumentDefinitionVersionId =
                    validatedDefinition.Version.Id,

                AssessmentId =
                    assessmentId,

                Title =
                    title,

                SortOrder =
                    maxSortOrder + 1,

                BindingMode =
                    ManagedDocumentBindingModes
                        .Independent,

                WorkflowState =
                    ManagedDocumentWorkflowStates
                        .Draft,

                NextContentRevisionNumber =
                    1,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now,

                CreatedByUserId =
                    context.UserId,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var ssp =
            new AssessmentSystemSecurityPlan
            {
                AssessmentId =
                    assessmentId,

                ManagedDocumentId =
                    document.Id,

                ManagedDocumentDefinitionVersionId =
                    validatedDefinition.Version.Id,

                GenerationNumber =
                    1,

                CreatedByUserId =
                    context.UserId,

                ActorOrganizationId =
                    context.ActorOrganizationId,

                TargetOrganizationId =
                    organizationId,

                AccessPath =
                    context.AccessPath.ToString(),

                AccessGrantId =
                    context.AccessGrantId,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var source =
            BuildGenerationSource(
                assessment.Description,
                workspace);

        var generated =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    validatedDefinition.Template,
                    validatedDefinition.Version.Id,
                    validatedDefinition
                        .Version
                        .VersionNumber,
                    generationNumber:
                        1,
                    generatedAtUtc:
                        now,
                    source:
                        source);

        var revision =
            CreateGeneratedRevision(
                document,
                request.GenerationId,
                generated,
                context,
                organizationId,
                now);

        document.CurrentContentRevisionId =
            revision.Id;

        document.NextContentRevisionNumber++;

        ssp.LastGeneratedContentRevisionId =
            revision.Id;

        ssp.LastGeneratedAtUtc =
            now;

        ssp.LastGeneratedByUserId =
            context.UserId;

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        db.ManagedDocuments.Add(
            document);

        db.AssessmentSystemSecurityPlans.Add(
            ssp);

        db.ManagedDocumentContentRevisions.Add(
            revision);

        AddAudit(
            db,
            context,
            organizationId,
            ssp,
            document,
            "Initialized",
            fromState:
                null,
            toState:
                document.WorkflowState,
            detail:
                new
                {
                    DefinitionVersionId =
                        validatedDefinition.Version.Id,

                    DefinitionVersionNumber =
                        validatedDefinition
                            .Version
                            .VersionNumber,

                    GenerationId =
                        request.GenerationId,

                    GenerationNumber =
                        ssp.GenerationNumber,

                    ContentRevisionId =
                        revision.Id,

                    revision.RevisionNumber,
                    revision.ContentSchemaVersion,
                    revision.ContentLengthBytes,
                    revision.ContentSha256Hash
                });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(
            ssp,
            assessment.ConcurrencyToken,
            document,
            revision);
    }

    public async Task<AssessmentSystemSecurityPlanResult>
        GenerateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            GenerateAssessmentSystemSecurityPlanRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        RequireGuid(
            request.GenerationId,
            "ssp.generation_id.required",
            "A non-empty SSP generation identifier is required.");

        RequireGuid(
            request.ExpectedAssessmentConcurrencyToken,
            "ssp.assessment_concurrency.required",
            "The expected Assessment concurrency token is required.");

        RequireGuid(
            request.ExpectedSspConcurrencyToken,
            "ssp.concurrency.required",
            "The expected SSP concurrency token is required.");

        RequireGuid(
            request.ExpectedDocumentConcurrencyToken,
            "ssp.document_concurrency.required",
            "The expected SSP document concurrency token is required.");

        var context =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var assessment =
            await db.Assessments
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.assessment.not_found",
                    "Assessment was not found.");

        var ssp =
            await db.AssessmentSystemSecurityPlans
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.not_found",
                    "The Assessment does not have a System Security Plan.");

        RequireTarget(
            ssp.TargetOrganizationId,
            organizationId);

        var document =
            await db.ManagedDocuments
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            ssp.ManagedDocumentId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
                ?? throw Conflict(
                    "ssp.document.invalid",
                    "The SSP Managed Document binding is invalid.");

        if (
            document
                .ManagedDocumentDefinitionVersionId !=
            ssp.ManagedDocumentDefinitionVersionId
        )
        {
            throw Conflict(
                "ssp.definition_binding.invalid",
                "The SSP definition-version binding is inconsistent.");
        }

        var priorUseOfGenerationId =
            await db.ManagedDocumentContentRevisions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        x.ClientSaveId ==
                            request.GenerationId,
                    cancellationToken);

        if (priorUseOfGenerationId is not null)
        {
            if (
                ssp.LastGeneratedContentRevisionId ==
                    priorUseOfGenerationId.Id &&
                document.CurrentContentRevisionId ==
                    priorUseOfGenerationId.Id
            )
            {
                return ToResult(
                    ssp,
                    assessment.ConcurrencyToken,
                    document,
                    priorUseOfGenerationId);
            }

            throw Conflict(
                "ssp.generation_id.reused",
                "The SSP generation identifier has already been used for a different content state.");
        }

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "ssp.assessment.finalized",
                "A finalized Assessment cannot regenerate its System Security Plan.");
        }

        if (document.IsArchived)
        {
            throw Conflict(
                "ssp.document.archived",
                "An archived SSP document cannot be regenerated.");
        }

        if (document.IsFinalized)
        {
            throw Conflict(
                "ssp.document.finalized",
                "A finalized SSP document is immutable.");
        }

        if (
            document.WorkflowState !=
                ManagedDocumentWorkflowStates.Draft &&
            document.WorkflowState !=
                ManagedDocumentWorkflowStates.Rejected
        )
        {
            throw Conflict(
                "ssp.workflow.read_only",
                $"SSP generation is not allowed while the document is in '{document.WorkflowState}'.");
        }

        RequireConcurrency(
            assessment.ConcurrencyToken,
            request.ExpectedAssessmentConcurrencyToken,
            "ssp.assessment.concurrency_conflict",
            "The Assessment changed since it was loaded.");

        RequireConcurrency(
            ssp.ConcurrencyToken,
            request.ExpectedSspConcurrencyToken,
            "ssp.concurrency_conflict",
            "The SSP changed since it was loaded.");

        RequireConcurrency(
            document.ConcurrencyToken,
            request.ExpectedDocumentConcurrencyToken,
            "ssp.document.concurrency_conflict",
            "The SSP document changed since it was loaded.");

        var now =
            DateTime.UtcNow;

        var activeLeaseExists =
            await db.ManagedDocumentEditLeases
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.ManagedDocumentId ==
                            document.Id &&
                        !x.ReleasedAtUtc.HasValue &&
                        x.ExpiresAtUtc > now,
                    cancellationToken);

        if (activeLeaseExists)
        {
            throw Conflict(
                "ssp.edit_lease.active",
                "Release the active SSP edit lease before regenerating the System Security Plan.");
        }

        if (!document.CurrentContentRevisionId.HasValue)
        {
            throw Conflict(
                "ssp.content.missing",
                "The SSP does not have a current governed content revision.");
        }

        var currentRevision =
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
                    "ssp.content.invalid",
                    "The current SSP content revision pointer is invalid.");

        var validatedDefinition =
            await RequireDefinitionVersionAsync(
                db,
                organizationId,
                ssp.ManagedDocumentDefinitionVersionId,
                cancellationToken);

        if (ssp.GenerationNumber == int.MaxValue)
        {
            throw Conflict(
                "ssp.generation_number_exhausted",
                "The SSP generation sequence cannot be incremented.");
        }

        if (
            document.NextContentRevisionNumber < 1 ||
            document.NextContentRevisionNumber ==
                int.MaxValue
        )
        {
            throw Conflict(
                "ssp.content_revision_sequence_invalid",
                "The SSP content revision sequence is invalid.");
        }

        var generationNumber =
            ssp.GenerationNumber + 1;

        var workspace =
            await _assessmentExecution
                .GetWorkspaceAsync(
                    db,
                    organizationId,
                    assessmentId,
                    cancellationToken);

        var source =
            BuildGenerationSource(
                assessment.Description,
                workspace);

        var generated =
            AssessmentSystemSecurityPlanTemplateRules
                .Generate(
                    validatedDefinition.Template,
                    validatedDefinition.Version.Id,
                    validatedDefinition
                        .Version
                        .VersionNumber,
                    generationNumber,
                    now,
                    source,
                    currentRevision.ContentJson);

        document.ConcurrencyToken =
            Guid.NewGuid();

        var revision =
            CreateGeneratedRevision(
                document,
                request.GenerationId,
                generated,
                context,
                organizationId,
                now);

        document.CurrentContentRevisionId =
            revision.Id;

        document.NextContentRevisionNumber++;

        document.UpdatedAtUtc =
            now;

        ssp.GenerationNumber =
            generationNumber;

        ssp.LastGeneratedContentRevisionId =
            revision.Id;

        ssp.LastGeneratedAtUtc =
            now;

        ssp.LastGeneratedByUserId =
            context.UserId;

        ssp.UpdatedAtUtc =
            now;

        ssp.ConcurrencyToken =
            Guid.NewGuid();

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        db.ManagedDocumentContentRevisions.Add(
            revision);

        AddAudit(
            db,
            context,
            organizationId,
            ssp,
            document,
            "Generated",
            document.WorkflowState,
            document.WorkflowState,
            new
            {
                DefinitionVersionId =
                    validatedDefinition.Version.Id,

                DefinitionVersionNumber =
                    validatedDefinition
                        .Version
                        .VersionNumber,

                GenerationId =
                    request.GenerationId,

                GenerationNumber =
                    generationNumber,

                PreviousContentRevisionId =
                    currentRevision.Id,

                ContentRevisionId =
                    revision.Id,

                revision.RevisionNumber,
                revision.ContentSchemaVersion,
                revision.ContentLengthBytes,
                revision.ContentSha256Hash
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(
            ssp,
            assessment.ConcurrencyToken,
            document,
            revision);
    }

    public async Task<
        IReadOnlyList<
            AssessmentSystemSecurityPlanRevisionDescriptor>>
        ListRevisionsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        await RequireContextAsync(
            organizationId,
            assessmentId,
            cancellationToken);

        var ssp =
            await RequireReadableSspAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        var revisions =
            await db.ManagedDocumentContentRevisions
                .AsNoTracking()
                .Where(
                    x =>
                        x.ManagedDocumentId ==
                            ssp.ManagedDocumentId)
                .OrderByDescending(
                    x => x.RevisionNumber)
                .ThenByDescending(
                    x => x.CreatedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        return revisions
            .Select(ToDescriptor)
            .ToArray();
    }

    public async Task<
        AssessmentSystemSecurityPlanRevisionResult>
        GetRevisionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid revisionId,
            CancellationToken cancellationToken =
                default)
    {
        RequireGuid(
            revisionId,
            "ssp.revision.required",
            "An SSP content revision identifier is required.");

        await RequireContextAsync(
            organizationId,
            assessmentId,
            cancellationToken);

        var ssp =
            await RequireReadableSspAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        var revision =
            await db.ManagedDocumentContentRevisions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == revisionId &&
                        x.ManagedDocumentId ==
                            ssp.ManagedDocumentId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.revision.not_found",
                    "The SSP content revision was not found.");

        return ToRevisionResult(
            revision);
    }

    private async Task<AssessmentSystemSecurityPlan>
        RequireReadableSspAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var assessmentExists =
            await db.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (!assessmentExists)
        {
            throw NotFound(
                "ssp.assessment.not_found",
                "Assessment was not found.");
        }

        var ssp =
            await db.AssessmentSystemSecurityPlans
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.not_found",
                    "The Assessment does not have a System Security Plan.");

        RequireTarget(
            ssp.TargetOrganizationId,
            organizationId);

        var validDocumentBinding =
            await db.ManagedDocuments
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            ssp.ManagedDocumentId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.ManagedDocumentDefinitionVersionId ==
                            ssp.ManagedDocumentDefinitionVersionId,
                    cancellationToken);

        if (!validDocumentBinding)
        {
            throw Conflict(
                "ssp.document.invalid",
                "The SSP Managed Document binding is invalid.");
        }

        return ssp;
    }

    private static async Task<
        ManagedDocumentContentRevision?>
        GetCurrentRevisionAsync(
            TenantDbContext db,
            ManagedDocument document,
            CancellationToken cancellationToken)
    {
        if (!document.CurrentContentRevisionId.HasValue)
        {
            return null;
        }

        return await db.ManagedDocumentContentRevisions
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
                "ssp.content.invalid",
                "The current SSP content revision pointer is invalid.");
    }

    private static async Task<ValidatedDefinitionVersion>
        RequireDefinitionVersionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid definitionVersionId,
            CancellationToken cancellationToken)
    {
        var version =
            await db.ManagedDocumentDefinitionVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            definitionVersionId,
                    cancellationToken)
                ?? throw NotFound(
                    "ssp.definition_version.not_found",
                    "The SSP document definition version was not found.");

        var definition =
            await db.ManagedDocumentDefinitions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            version
                                .ManagedDocumentDefinitionId,
                    cancellationToken)
                ?? throw Conflict(
                    "ssp.definition.invalid",
                    "The SSP document definition binding is invalid.");

        if (
            definition.TargetOrganizationId !=
            organizationId
        )
        {
            throw Forbidden(
                "ssp.definition.wrong_target",
                "The SSP definition does not belong to the active Target Organization.");
        }

        if (definition.IsArchived)
        {
            throw Conflict(
                "ssp.definition.archived",
                "An archived SSP definition cannot initialize or regenerate an SSP.");
        }

        if (
            !string.Equals(
                version.State,
                ManagedDocumentDefinitionStates
                    .Published,
                StringComparison.Ordinal)
        )
        {
            throw Conflict(
                "ssp.definition_version.not_published",
                "Only a published SSP document definition version may be used.");
        }

        if (
            !string.Equals(
                version.DocumentTypeKey,
                ManagedDocumentTypes
                    .SystemSecurityPlan,
                StringComparison.Ordinal)
        )
        {
            throw BadRequest(
                "ssp.definition_version.wrong_type",
                "The selected document definition version is not a System Security Plan.");
        }

        var template =
            AssessmentSystemSecurityPlanTemplateRules
                .ParseTemplate(
                    version.MetadataSchemaJson);

        return new ValidatedDefinitionVersion(
            definition,
            version,
            template);
    }

    private static
        ManagedDocumentContentRevision
        CreateGeneratedRevision(
            ManagedDocument document,
            Guid generationId,
            AssessmentSspGeneratedContent generated,
            ActiveSecurityContext context,
            Guid organizationId,
            DateTime now)
    {
        if (document.NextContentRevisionNumber < 1)
        {
            throw Conflict(
                "ssp.content_revision_sequence_invalid",
                "The SSP content revision sequence is invalid.");
        }

        return new ManagedDocumentContentRevision
        {
            ManagedDocumentId =
                document.Id,

            RevisionNumber =
                document.NextContentRevisionNumber,

            ParentRevisionId =
                document.CurrentContentRevisionId,

            EditLeaseId =
                null,

            ClientSaveId =
                generationId,

            ContentJson =
                generated.ContentJson,

            ContentSchemaVersion =
                generated.ContentSchemaVersion,

            ContentLengthBytes =
                generated.ContentLengthBytes,

            ContentSha256Hash =
                generated.ContentSha256Hash,

            CreatedByUserId =
                context.UserId,

            ActorOrganizationId =
                context.ActorOrganizationId,

            TargetOrganizationId =
                organizationId,

            AccessPath =
                context.AccessPath.ToString(),

            AccessGrantId =
                context.AccessGrantId,

            CreatedAtUtc =
                now,

            ResultingDocumentConcurrencyToken =
                document.ConcurrencyToken
        };
    }

    private static AssessmentSspGenerationSource
        BuildGenerationSource(
            string? assessmentDescription,
            AssessmentExecutionWorkspaceResult
                workspace)
    {
        return new AssessmentSspGenerationSource(
            AssessmentId:
                workspace.AssessmentId,

            AssessmentName:
                workspace.AssessmentName,

            AssessmentDescription:
                assessmentDescription,

            FrameworkId:
                workspace.FrameworkId,

            FrameworkVersionId:
                workspace.FrameworkVersionId,

            Framework:
                workspace.Framework,

            Level:
                workspace.Level,

            Revision:
                workspace.Revision,

            AssessmentType:
                workspace.AssessmentType,

            Status:
                workspace.Status,

            Outcome:
                workspace.Outcome,

            AssessmentVersionNumber:
                workspace.VersionNumber,

            Nodes:
                workspace.Nodes
                    .Select(
                        node =>
                            new AssessmentSspGenerationNode(
                                Code:
                                    node.Code,

                                Title:
                                    node.Title,

                                SortOrder:
                                    node.SortOrder,

                                Determination:
                                    node.Determination,

                                WorkflowState:
                                    node.WorkflowState,

                                EvaluationState:
                                    node.EvaluationState,

                                ResponsibilityType:
                                    node.ResponsibilityType,

                                InheritedFromOrganizationId:
                                    node.InheritedFromOrganizationId,

                                SharedResponsibilityNotes:
                                    node.SharedResponsibilityNotes,

                                ImplementationStatement:
                                    node.ImplementationStatement,

                                AssessmentNotes:
                                    node.AssessmentNotes,

                                DeterminationRationale:
                                    node.DeterminationRationale))
                    .ToArray());
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var context =
            await _currentSecurityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (context is null)
        {
            throw Forbidden(
                "ssp.security_context.required",
                "An active security context is required.");
        }

        if (
            context.TargetOrganizationId !=
            organizationId
        )
        {
            throw Forbidden(
                "ssp.security_context.wrong_target",
                "The requested organization does not match the active Target Organization.");
        }

        if (
            context.AssessmentId.HasValue &&
            context.AssessmentId.Value !=
                assessmentId
        )
        {
            throw Forbidden(
                "ssp.security_context.wrong_assessment",
                "The active security context is scoped to a different Assessment.");
        }

        return context;
    }

    private static void AddAudit(
        TenantDbContext db,
        ActiveSecurityContext context,
        Guid organizationId,
        AssessmentSystemSecurityPlan ssp,
        ManagedDocument document,
        string action,
        string? fromState,
        string? toState,
        object? detail)
    {
        db.ManagedDocumentRegistryAuditEvents.Add(
            new ManagedDocumentRegistryAuditEvent
            {
                EntityType =
                    "AssessmentSystemSecurityPlan",

                EntityId =
                    ssp.Id,

                ManagedDocumentId =
                    document.Id,

                ManagedDocumentVersionId =
                    null,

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
                    context.AccessGrantId,

                CreatedAtUtc =
                    DateTime.UtcNow
            });
    }

    private static AssessmentSystemSecurityPlanResult
        ToResult(
            AssessmentSystemSecurityPlan ssp,
            Guid assessmentConcurrencyToken,
            ManagedDocument document,
            ManagedDocumentContentRevision?
                revision)
    {
        return new AssessmentSystemSecurityPlanResult(
            SspId:
                ssp.Id,

            AssessmentId:
                ssp.AssessmentId,

            ManagedDocumentId:
                ssp.ManagedDocumentId,

            ManagedDocumentDefinitionVersionId:
                ssp.ManagedDocumentDefinitionVersionId,

            GenerationNumber:
                ssp.GenerationNumber,

            LastGeneratedContentRevisionId:
                ssp.LastGeneratedContentRevisionId,

            LastGeneratedAtUtc:
                ssp.LastGeneratedAtUtc,

            WorkflowState:
                document.WorkflowState,

            IsFinalized:
                document.IsFinalized,

            ReviewContentRevisionId:
                document.ReviewContentRevisionId,

            FinalizedContentRevisionId:
                document.FinalizedContentRevisionId,

            AssessmentConcurrencyToken:
                assessmentConcurrencyToken,

            DocumentConcurrencyToken:
                document.ConcurrencyToken,

            SspConcurrencyToken:
                ssp.ConcurrencyToken,

            ContentRevisionNumber:
                revision?.RevisionNumber,

            ContentSchemaVersion:
                revision?.ContentSchemaVersion,

            ContentLengthBytes:
                revision?.ContentLengthBytes,

            ContentSha256Hash:
                revision?.ContentSha256Hash);
    }

    private static
        AssessmentSystemSecurityPlanRevisionDescriptor
        ToDescriptor(
            ManagedDocumentContentRevision revision)
    {
        return new
            AssessmentSystemSecurityPlanRevisionDescriptor(
                RevisionId:
                    revision.Id,

                RevisionNumber:
                    revision.RevisionNumber,

                ClientSaveId:
                    revision.ClientSaveId,

                ContentSchemaVersion:
                    revision.ContentSchemaVersion,

                ContentLengthBytes:
                    revision.ContentLengthBytes,

                ContentSha256Hash:
                    revision.ContentSha256Hash,

                CreatedByUserId:
                    revision.CreatedByUserId,

                ActorOrganizationId:
                    revision.ActorOrganizationId,

                TargetOrganizationId:
                    revision.TargetOrganizationId,

                AccessPath:
                    revision.AccessPath,

                AccessGrantId:
                    revision.AccessGrantId,

                CreatedAtUtc:
                    revision.CreatedAtUtc);
    }

    private static
        AssessmentSystemSecurityPlanRevisionResult
        ToRevisionResult(
            ManagedDocumentContentRevision revision)
    {
        return new
            AssessmentSystemSecurityPlanRevisionResult(
                RevisionId:
                    revision.Id,

                RevisionNumber:
                    revision.RevisionNumber,

                ClientSaveId:
                    revision.ClientSaveId,

                ContentSchemaVersion:
                    revision.ContentSchemaVersion,

                ContentJson:
                    revision.ContentJson,

                ContentLengthBytes:
                    revision.ContentLengthBytes,

                ContentSha256Hash:
                    revision.ContentSha256Hash,

                CreatedByUserId:
                    revision.CreatedByUserId,

                ActorOrganizationId:
                    revision.ActorOrganizationId,

                TargetOrganizationId:
                    revision.TargetOrganizationId,

                AccessPath:
                    revision.AccessPath,

                AccessGrantId:
                    revision.AccessGrantId,

                CreatedAtUtc:
                    revision.CreatedAtUtc);
    }

    private static string NormalizeTitle(
        string? requestedTitle,
        string definitionTitle)
    {
        var title =
            string.IsNullOrWhiteSpace(
                requestedTitle)
                ? definitionTitle?.Trim()
                : requestedTitle.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            throw Conflict(
                "ssp.title.invalid",
                "The SSP definition does not provide a valid document title.");
        }

        if (title.Length > 500)
        {
            throw BadRequest(
                "ssp.title.too_long",
                "The SSP title cannot exceed 500 characters.");
        }

        return title;
    }

    private static void RequireTarget(
        Guid actualTargetOrganizationId,
        Guid expectedTargetOrganizationId)
    {
        if (
            actualTargetOrganizationId !=
            expectedTargetOrganizationId
        )
        {
            throw Forbidden(
                "ssp.wrong_target",
                "The SSP does not belong to the active Target Organization.");
        }
    }

    private static void RequireConcurrency(
        Guid actual,
        Guid expected,
        string code,
        string message)
    {
        if (actual != expected)
        {
            throw Conflict(
                code,
                message);
        }
    }

    private static void RequireGuid(
        Guid value,
        string code,
        string message)
    {
        if (value == Guid.Empty)
        {
            throw BadRequest(
                code,
                message);
        }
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
                "ssp.persistence.concurrency_conflict",
                "The SSP changed concurrently. Refresh and retry the operation.");
        }
        catch (DbUpdateException)
        {
            throw Conflict(
                "ssp.persistence.conflict",
                "The SSP operation conflicts with existing persisted state.");
        }
    }

    private static
        AssessmentSystemSecurityPlanTenantException
        BadRequest(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static
        AssessmentSystemSecurityPlanTenantException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        AssessmentSystemSecurityPlanTenantException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static
        AssessmentSystemSecurityPlanTenantException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private sealed record ValidatedDefinitionVersion(
        ManagedDocumentDefinition Definition,
        ManagedDocumentDefinitionVersion Version,
        AssessmentSspTemplateDefinition Template);
}