using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class
    AssessmentExecutionTenantService
{
    /*
     * Canonical generic Document relationship vocabulary for
     * an assessment-materialized framework node.
     *
     * This is relationship metadata only. Documents remain
     * canonical ManagedDocument records.
     */
    private const string
        AssessmentNodeDocumentTargetType =
            "AssessmentNode";

    public async Task<
        AssessmentObjectiveConnectedWorkspaceResult>
        GetObjectiveConnectedWorkspaceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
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

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        var logicalNodeId =
            context.Node.LogicalNodeId;

        var canViewArtifacts =
            current.Permissions.Contains(
                ArtyPermissions.Artifact.View);

        var canViewDocuments =
            current.Permissions.Contains(
                ArtyPermissions.Document.View);

        var canViewFindings =
            current.Permissions.Contains(
                ArtyPermissions.Finding.View);

        var canViewTasks =
            current.Permissions.Contains(
                ArtyPermissions.Work.View);

        IReadOnlyList<
            AssessmentObjectiveArtifactProjectionResult>
            artifacts =
                Array.Empty<
                    AssessmentObjectiveArtifactProjectionResult>();

        IReadOnlyList<
            AssessmentObjectiveDocumentProjectionResult>
            documentation =
                Array.Empty<
                    AssessmentObjectiveDocumentProjectionResult>();

        IReadOnlyList<
            AssessmentObjectiveFindingProjectionResult>
            findings =
                Array.Empty<
                    AssessmentObjectiveFindingProjectionResult>();

        IReadOnlyList<
            AssessmentObjectiveTaskProjectionResult>
            tasks =
                Array.Empty<
                    AssessmentObjectiveTaskProjectionResult>();

        if (canViewArtifacts)
        {
            artifacts =
                await (
                    from relationship
                        in db.Set<
                                AssessmentArtifactRelationship>()
                            .AsNoTracking()
                    join requirement
                        in db.Set<
                                AssessmentArtifactRequirement>()
                            .AsNoTracking()
                        on relationship
                            .AssessmentArtifactRequirementId
                        equals requirement.Id
                    where
                        relationship.AssessmentId ==
                            assessmentId &&
                        requirement.AssessmentId ==
                            assessmentId &&
                        relationship.LogicalNodeId ==
                            logicalNodeId
                    orderby
                        requirement.Name,
                        relationship.Id
                    select
                        new AssessmentObjectiveArtifactProjectionResult(
                            relationship.Id,
                            requirement.Id,
                            requirement.ArtifactId,
                            requirement.Name,
                            requirement.ArtifactType,
                            relationship.RelationshipType,
                            relationship.ReferenceMode,
                            requirement.ArtifactId.HasValue)
                )
                .ToArrayAsync(
                    cancellationToken);
        }

        if (canViewDocuments)
        {
            documentation =
                await (
                    from mapping
                        in db.Set<
                                ManagedDocumentMapping>()
                            .AsNoTracking()
                    join document
                        in db.Set<
                                ManagedDocument>()
                            .AsNoTracking()
                        on mapping.ManagedDocumentId
                        equals document.Id
                    where
                        mapping.TargetType ==
                            AssessmentNodeDocumentTargetType &&
                        mapping.TargetId ==
                            assessmentNodeId &&
                        !document.IsArchived
                    orderby
                        document.Title,
                        mapping.Id
                    select
                        new AssessmentObjectiveDocumentProjectionResult(
                            mapping.Id,
                            document.Id,
                            mapping.ManagedDocumentVersionId,
                            document.Title,
                            document.WorkflowState,
                            mapping.RelationshipType,
                            mapping.TargetStableKey,
                            mapping.PageStart,
                            document.ConcurrencyToken)
                )
                .ToArrayAsync(
                    cancellationToken);
        }

        if (canViewFindings)
        {
            findings =
                await db.Set<
                        AssessmentFinding>()
                    .AsNoTracking()
                    .Where(
                        finding =>
                            finding.AssessmentId ==
                                assessmentId &&
                            finding.AssessmentFrameworkNodeId ==
                                assessmentNodeId &&
                            !finding.IsArchived)
                    .OrderBy(
                        finding =>
                            finding.ReferenceCode)
                    .ThenBy(
                        finding =>
                            finding.Title)
                    .ThenBy(
                        finding =>
                            finding.Id)
                    .Select(
                        finding =>
                            new AssessmentObjectiveFindingProjectionResult(
                                finding.Id,
                                finding.ReferenceCode,
                                finding.FindingTypeKey,
                                finding.Title,
                                finding.SeverityKey,
                                finding.LifecycleState,
                                finding.ConcurrencyToken))
                    .ToArrayAsync(
                        cancellationToken);
        }

        if (canViewTasks)
        {
            var taskIds =
                await db.Set<
                        AssessmentWorkItemLink>()
                    .AsNoTracking()
                    .Where(
                        link =>
                            link.LinkType ==
                                WorkItemLinkTypes
                                    .AssessmentNode &&
                            link.TargetId ==
                                assessmentNodeId &&
                            !link.IsRevoked)
                    .Select(
                        link =>
                            link.WorkItemId)
                    .Distinct()
                    .ToArrayAsync(
                        cancellationToken);

            if (taskIds.Length > 0)
            {
                tasks =
                    await db.Set<
                            AssessmentWorkItem>()
                        .AsNoTracking()
                        .Where(
                            item =>
                                item.AssessmentId ==
                                    assessmentId &&
                                taskIds.Contains(
                                    item.Id) &&
                                !item.IsArchived)
                        .OrderBy(
                            item =>
                                item.DueAtUtc ==
                                null)
                        .ThenBy(
                            item =>
                                item.DueAtUtc)
                        .ThenBy(
                            item =>
                                item.WorkItemKey)
                        .ThenBy(
                            item =>
                                item.Id)
                        .Select(
                            item =>
                                new AssessmentObjectiveTaskProjectionResult(
                                    item.Id,
                                    item.WorkItemKey,
                                    item.Title,
                                    item.Status,
                                    item.Priority,
                                    item.OwnerUserId,
                                    item.DueAtUtc,
                                    item.ConcurrencyToken))
                        .ToArrayAsync(
                            cancellationToken);
            }
        }

        return new
            AssessmentObjectiveConnectedWorkspaceResult(
                assessmentId,
                assessmentNodeId,
                logicalNodeId,
                new AssessmentObjectiveConnectedSection<
                    AssessmentObjectiveArtifactProjectionResult>(
                        canViewArtifacts,
                        artifacts),
                new AssessmentObjectiveConnectedSection<
                    AssessmentObjectiveDocumentProjectionResult>(
                        canViewDocuments,
                        documentation),
                new AssessmentObjectiveConnectedSection<
                    AssessmentObjectiveFindingProjectionResult>(
                        canViewFindings,
                        findings),
                new AssessmentObjectiveConnectedSection<
                    AssessmentObjectiveTaskProjectionResult>(
                        canViewTasks,
                        tasks),
                new AssessmentObjectiveConnectedCountsResult(
                    artifacts.Count,
                    documentation.Count,
                    findings.Count,
                    tasks.Count));
    }
}