using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Ssp;

public sealed partial class
    AssessmentSystemSecurityPlanTenantService
{
    public async Task<ManagedDocumentEditingStateResult>
        GetEditingStateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var binding =
            await RequireGovernedSspAsync(
                db,
                organizationId,
                assessmentId,
                requireMutable:
                    false,
                cancellationToken);

        return await _documentEditing.GetStateAsync(
            db,
            organizationId,
            binding.Document.Id,
            cancellationToken);
    }

    public async Task<ManagedDocumentEditLeaseResult>
        AcquireEditLeaseAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            AcquireManagedDocumentEditLeaseRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        var binding =
            await RequireGovernedSspAsync(
                db,
                organizationId,
                assessmentId,
                requireMutable:
                    true,
                cancellationToken);

        return await _documentEditing.AcquireLeaseAsync(
            db,
            organizationId,
            binding.Document.Id,
            request,
            cancellationToken);
    }

    public async Task<ManagedDocumentEditLeaseResult>
        HeartbeatEditLeaseAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            ManagedDocumentEditHeartbeatRequest request,
            CancellationToken cancellationToken =
                default)
    {
        var binding =
            await RequireGovernedSspAsync(
                db,
                organizationId,
                assessmentId,
                requireMutable:
                    true,
                cancellationToken);

        return await _documentEditing.HeartbeatAsync(
            db,
            organizationId,
            binding.Document.Id,
            request,
            cancellationToken);
    }

    public async Task<ManagedDocumentContentRevisionResult>
        AutosaveAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            ManagedDocumentAutosaveRequest request,
            CancellationToken cancellationToken =
                default)
    {
        var binding =
            await RequireGovernedSspAsync(
                db,
                organizationId,
                assessmentId,
                requireMutable:
                    true,
                cancellationToken);

        if (
            !binding.Document
                .CurrentContentRevisionId
                .HasValue)
        {
            throw Conflict(
                "ssp.content.missing",
                "The SSP does not have a governed current content revision.");
        }

        var currentRevision =
            await db.ManagedDocumentContentRevisions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            binding.Document
                                .CurrentContentRevisionId
                                .Value &&
                        x.ManagedDocumentId ==
                            binding.Document.Id,
                    cancellationToken)
                ?? throw Conflict(
                    "ssp.content.invalid",
                    "The current SSP content revision pointer is invalid.");

        var validatedDefinition =
            await RequireDefinitionVersionAsync(
                db,
                organizationId,
                binding.Ssp
                    .ManagedDocumentDefinitionVersionId,
                cancellationToken);

        var governedContent =
            AssessmentSystemSecurityPlanEditableContentRules
                .MergeEditableBodies(
                    currentRevision.ContentJson,
                    request.ContentJson,
                    validatedDefinition.Template);

        var governedRequest =
            request with
            {
                ContentJson =
                    governedContent,

                ContentSchemaVersion =
                    AssessmentSystemSecurityPlanTemplateRules
                        .ContentSchemaVersion
            };

        return await _documentEditing.AutosaveAsync(
            db,
            organizationId,
            binding.Document.Id,
            governedRequest,
            cancellationToken);
    }

    public async Task<ManagedDocumentEditLeaseResult>
        ReleaseEditLeaseAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            ReleaseManagedDocumentEditLeaseRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        var binding =
            await RequireGovernedSspAsync(
                db,
                organizationId,
                assessmentId,
                requireMutable:
                    false,
                cancellationToken);

        return await _documentEditing.ReleaseLeaseAsync(
            db,
            organizationId,
            binding.Document.Id,
            request,
            cancellationToken);
    }

    public Task<AssessmentSystemSecurityPlanResult>
        SubmitAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            AssessmentSystemSecurityPlanWorkflowRequest
                request,
            CancellationToken cancellationToken =
                default) =>
        TransitionSspAsync(
            db,
            organizationId,
            assessmentId,
            request,
            SspWorkflowAction.Submit,
            cancellationToken);

    public Task<AssessmentSystemSecurityPlanResult>
        RejectAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            AssessmentSystemSecurityPlanWorkflowRequest
                request,
            CancellationToken cancellationToken =
                default) =>
        TransitionSspAsync(
            db,
            organizationId,
            assessmentId,
            request,
            SspWorkflowAction.Reject,
            cancellationToken);

    public Task<AssessmentSystemSecurityPlanResult>
        ApproveAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            AssessmentSystemSecurityPlanWorkflowRequest
                request,
            CancellationToken cancellationToken =
                default) =>
        TransitionSspAsync(
            db,
            organizationId,
            assessmentId,
            request,
            SspWorkflowAction.Approve,
            cancellationToken);

    public Task<AssessmentSystemSecurityPlanResult>
        FinalizeAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            AssessmentSystemSecurityPlanWorkflowRequest
                request,
            CancellationToken cancellationToken =
                default) =>
        TransitionSspAsync(
            db,
            organizationId,
            assessmentId,
            request,
            SspWorkflowAction.Finalize,
            cancellationToken);

    private async Task<
        AssessmentSystemSecurityPlanResult>
        TransitionSspAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            AssessmentSystemSecurityPlanWorkflowRequest
                request,
            SspWorkflowAction action,
            CancellationToken cancellationToken)
    {
        var binding =
            await RequireGovernedSspAsync(
                db,
                organizationId,
                assessmentId,
                requireMutable:
                    true,
                cancellationToken);

        if (
            request.ExpectedDocumentConcurrencyToken ==
                Guid.Empty)
        {
            throw BadRequest(
                "ssp.document_concurrency.required",
                "The expected SSP document concurrency token is required.");
        }

        var documentRequest =
            new ManagedDocumentWorkflowRequest(
                request.ExpectedDocumentConcurrencyToken,
                request.Comment);

        switch (action)
        {
            case SspWorkflowAction.Submit:
                await _documentRegistry
                    .SubmitAssessmentSystemSecurityPlanAsync(
                        db,
                        organizationId,
                        binding.Document.Id,
                        documentRequest,
                        cancellationToken);

                break;

            case SspWorkflowAction.Reject:
                await _documentRegistry
                    .RejectAssessmentSystemSecurityPlanAsync(
                        db,
                        organizationId,
                        binding.Document.Id,
                        documentRequest,
                        cancellationToken);

                break;

            case SspWorkflowAction.Approve:
                await _documentRegistry
                    .ApproveAssessmentSystemSecurityPlanAsync(
                        db,
                        organizationId,
                        binding.Document.Id,
                        documentRequest,
                        cancellationToken);

                break;

            case SspWorkflowAction.Finalize:
                await _documentRegistry
                    .FinalizeAssessmentSystemSecurityPlanAsync(
                        db,
                        organizationId,
                        binding.Document.Id,
                        documentRequest,
                        cancellationToken);

                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported SSP workflow action.");
        }

        return await GetAsync(
            db,
            organizationId,
            assessmentId,
            cancellationToken);
    }

    private async Task<GovernedSspBinding>
        RequireGovernedSspAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            bool requireMutable,
            CancellationToken cancellationToken)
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

        if (requireMutable)
        {
            if (assessment.IsFinalized)
            {
                throw Conflict(
                    "ssp.assessment.finalized",
                    "A finalized Assessment cannot modify its System Security Plan.");
            }

            if (document.IsArchived)
            {
                throw Conflict(
                    "ssp.document.archived",
                    "An archived SSP document cannot be modified.");
            }

            if (document.IsFinalized)
            {
                throw Conflict(
                    "ssp.document.finalized",
                    "A finalized SSP document is immutable.");
            }
        }

        return new GovernedSspBinding(
            ssp,
            assessment,
            document);
    }

    private enum SspWorkflowAction
    {
        Submit = 1,
        Reject = 2,
        Approve = 3,
        Finalize = 4
    }

    private sealed record GovernedSspBinding(
        AssessmentSystemSecurityPlan Ssp,
        Assessment Assessment,
        ManagedDocument Document);
}