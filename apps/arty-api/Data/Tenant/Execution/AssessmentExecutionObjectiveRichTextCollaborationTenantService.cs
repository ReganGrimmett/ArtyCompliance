using Arty.Api.Data.Tenant.RichText;
using Arty.Application.AssessmentExecution;
using Arty.Application.RichText;
using Arty.Application.Security;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class
    AssessmentExecutionTenantService
{
    public async Task
        AuthorizeObjectiveRichTextCollaborationAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            bool requireWrite,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        var knownField =
            string.Equals(
                fieldKey,
                "ImplementationStatement",
                StringComparison.Ordinal) ||
            string.Equals(
                fieldKey,
                "SummaryNotes",
                StringComparison.Ordinal) ||
            string.Equals(
                fieldKey,
                "C3PaoAssessmentNotes",
                StringComparison.Ordinal);

        if (!knownField)
        {
            throw ObjectiveValidation(
                "The governed Objective collaboration field is not recognized.");
        }

        var current =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequireObjectivePermission(
            current,
            ArtyPermissions
                .AssessmentObjective
                .View);

        if (requireWrite)
        {
            var requiredPermission =
                fieldKey switch
                {
                    "ImplementationStatement" =>
                        ArtyPermissions
                            .AssessmentObjective
                            .EditImplementationStatement,

                    "SummaryNotes" =>
                        ArtyPermissions
                            .AssessmentObjective
                            .EditSummaryNotes,

                    "C3PaoAssessmentNotes" =>
                        ArtyPermissions
                            .AssessmentObjective
                            .EditC3PaoAssessmentNotes,

                    _ =>
                        throw ObjectiveValidation(
                            "The governed Objective collaboration field is not recognized.")
                };

            RequireObjectivePermission(
                current,
                requiredPermission);
        }

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        var formalC3PaoField =
            string.Equals(
                fieldKey,
                "C3PaoAssessmentNotes",
                StringComparison.Ordinal);

        if (formalC3PaoField)
        {
            if (requireWrite)
            {
                await RequireFormalC3PaoContextAsync(
                    db,
                    current,
                    context.Assessment,
                    cancellationToken);

                return;
            }

            var formal =
                await CanUseFormalC3PaoContextAsync(
                    db,
                    current,
                    context.Assessment,
                    cancellationToken);

            var canViewFormalNotes =
                current.HasPermission(
                    ArtyPermissions
                        .AssessmentObjective
                        .EditC3PaoAssessmentNotes) ||
                current.HasPermission(
                    ArtyPermissions
                        .AssessmentObjective
                        .SetFinalDetermination) ||
                current.HasPermission(
                    ArtyPermissions
                        .AssessmentObjective
                        .EditC3PaoEvidenceStatus);

            if (
                !formal ||
                !canViewFormalNotes
            )
            {
                throw ObjectiveForbidden(
                    "The active security context cannot access formal C3PAO Assessment Notes collaboration.");
            }

            return;
        }

        if (
            requireWrite &&
            !AssessmentObjectiveOperationalLifecycleRules
                .CanEditPreparation(
                    context.Assessment
                        .IsFinalized,
                    context.Assessment
                        .Status,
                    context.Assessment
                        .WorkflowState)
        )
        {
            throw ObjectiveConflict(
                "Objective narrative collaboration is read-only in the current Assessment lifecycle state.");
        }
    }

    private static async Task
        ValidateObjectiveRichTextCommentAnchorsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            string fieldKey,
            int? schemaVersion,
            string? contentJson,
            CancellationToken cancellationToken)
    {
        if (
            !schemaVersion.HasValue &&
            string.IsNullOrWhiteSpace(
                contentJson)
        )
        {
            return;
        }

        if (
            !schemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(
                contentJson)
        )
        {
            throw ObjectiveValidation(
                "The governed Objective rich-text comment document is incomplete.");
        }

        var threadIds =
            GovernedRichTextRules
                .ExtractCommentThreadIds(
                    schemaVersion.Value,
                    contentJson);

        try
        {
            await
                GovernedRichTextPersistedCommentAnchorValidator
                    .ValidateAsync(
                        db,
                        organizationId,
                        "AssessmentObjectiveNarrative",
                        assessmentNodeId,
                        assessmentId,
                        fieldKey,
                        threadIds,
                        cancellationToken);
        }
        catch (
            GovernedRichTextPersistedCommentAnchorValidationException)
        {
            throw ObjectiveValidation(
                $"Objective {fieldKey} contains a comment reference that is unavailable in this Objective field scope.");
        }
    }
}
