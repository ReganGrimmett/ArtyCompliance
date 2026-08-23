using Arty.Application.Assessments;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

public sealed class AssessmentWorkspaceTenantService
{
    private readonly TenantDbContext _db;

    public AssessmentWorkspaceTenantService(
        TenantDbContext db)
    {
        _db = db;
    }

    public async Task<AssessmentWorkspaceResult?> GetAsync(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {
        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .Where(x => x.Id == assessmentId)
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Framework,
                    x.Level,
                    x.Revision,
                    x.Status,
                    x.WorkflowState,
                    x.IsFinalized,
                    x.ProgressPercent,
                    x.ReadinessPercent,
                    x.WorkflowSequenceNumber,
                    x.WorkflowStateChangedAtUtc,

                    EvidenceCount =
                        _db.Artifacts.Count(
                            a =>
                                a.AssessmentId == x.Id &&
                                !a.IsDeleted),

                    DocumentCount =
                        _db.ManagedDocuments.Count(
                            d =>
                                d.AssessmentId == x.Id &&
                                !d.IsArchived),

                    FinalizedDocumentCount =
                        _db.ManagedDocuments.Count(
                            d =>
                                d.AssessmentId == x.Id &&
                                d.IsFinalized &&
                                !d.IsArchived),

                    OpenFindings =
                        _db.Set<AssessmentFinding>()
                            .Count(
                                f =>
                                    f.AssessmentId == x.Id &&
                                    !f.IsArchived &&
                                    f.LifecycleState != "Closed"),

                    ClosedFindings =
                        _db.Set<AssessmentFinding>()
                            .Count(
                                f =>
                                    f.AssessmentId == x.Id &&
                                    f.LifecycleState == "Closed"),

                    TotalTasks =
                        _db.Set<AssessmentWorkItem>()
                            .Count(
                                t =>
                                    t.AssessmentId == x.Id &&
                                    !t.IsArchived),

                    CompletedTasks =
                        _db.Set<AssessmentWorkItem>()
                            .Count(
                                t =>
                                    t.AssessmentId == x.Id &&
                                    !t.IsArchived &&
                                    t.CompletedAtUtc != null),

                    TotalRequirements =
                        _db.AssessmentFrameworkNodes
                            .Count(
                                n =>
                                    n.AssessmentId == x.Id &&
                                    n.IsAssessable),

                    DeterminedRequirements =
                        _db.AssessmentFrameworkNodes
                            .Count(
                                n =>
                                    n.AssessmentId == x.Id &&
                                    n.IsAssessable &&
                                    n.Determination != null),

                    MetRequirements =
                        _db.AssessmentFrameworkNodes
                            .Count(
                                n =>
                                    n.AssessmentId == x.Id &&
                                    n.Determination == "Met"),

                    NotMetRequirements =
                        _db.AssessmentFrameworkNodes
                            .Count(
                                n =>
                                    n.AssessmentId == x.Id &&
                                    n.Determination == "NotMet")
                })
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (assessment is null)
        {
            return null;
        }

        return new AssessmentWorkspaceResult(
            assessment.Id,

            new AssessmentWorkspaceAssessmentSummary(
                assessment.Name,
                assessment.Framework,
                assessment.Level,
                assessment.Revision,
                assessment.Status,
                assessment.WorkflowState,
                assessment.IsFinalized,
                assessment.ProgressPercent,
                assessment.ReadinessPercent,
                null,
                null),

            new AssessmentWorkspaceWorkflowSummary(
                assessment.WorkflowState,
                assessment.WorkflowSequenceNumber,
                assessment.WorkflowStateChangedAtUtc,
                AssessmentWorkflowStateMachine
                    .GetAllowedTransitions(
                        assessment.WorkflowState)),

            new AssessmentWorkspaceExecutionSummary(
                assessment.TotalRequirements,
                assessment.DeterminedRequirements,
                assessment.MetRequirements,
                assessment.NotMetRequirements),

            new AssessmentWorkspaceEvidenceSummary(
                assessment.EvidenceCount,
                assessment.EvidenceCount),

            new AssessmentWorkspaceDocumentSummary(
                assessment.DocumentCount,
                assessment.FinalizedDocumentCount),

            new AssessmentWorkspaceFindingSummary(
                assessment.OpenFindings,
                assessment.ClosedFindings),

            new AssessmentWorkspaceTaskSummary(
                assessment.TotalTasks,
                assessment.CompletedTasks),

            new AssessmentWorkspaceAssuranceSummary(
                0,
                0));
    }
}

