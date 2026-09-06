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
            var relationshipRows =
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
                    select new
                    {
                        RelationshipId =
                            relationship.Id,

                        RequirementId =
                            requirement.Id,

                        requirement.ArtifactId,

                        RequirementName =
                            requirement.Name,

                        requirement.ArtifactType,

                        relationship.RelationshipType,

                        relationship.ReferenceMode,

                        RequirementStatus =
                            requirement.Status,

                        Source =
                            requirement.CollectionMethod,

                        requirement.SatisfiedAtUtc,

                        RequirementUpdatedAtUtc =
                            requirement.UpdatedAtUtc,

                        requirement.MaterializedAtUtc
                    }
                )
                .ToArrayAsync(
                    cancellationToken);

            var artifactIds =
                relationshipRows
                    .Where(
                        row =>
                            row.ArtifactId.HasValue)
                    .Select(
                        row =>
                            row.ArtifactId!.Value)
                    .Distinct()
                    .ToArray();

            var artifactSnapshots =
                artifactIds.Length == 0
                    ? Array.Empty<dynamic>()
                    : null;

            var artifactRows =
                artifactIds.Length == 0
                    ? Array.Empty<
                        ArtifactProjectionSnapshot>()
                    : await db.Set<Artifact>()
                        .AsNoTracking()
                        .Where(
                            artifact =>
                                artifactIds.Contains(
                                    artifact.Id) &&
                                artifact.AssessmentId ==
                                    assessmentId &&
                                !artifact.IsDeleted &&
                                !artifact.IsArchived)
                        .Select(
                            artifact =>
                                new ArtifactProjectionSnapshot(
                                    artifact.Id,
                                    artifact.Name,
                                    artifact.Status,
                                    artifact.CurrentVersionId,
                                    artifact.CurrentFinalizedVersionId,
                                    artifact.CreatedAtUtc,
                                    artifact.UpdatedAtUtc))
                        .ToArrayAsync(
                            cancellationToken);

            _ = artifactSnapshots;

            var artifactById =
                artifactRows.ToDictionary(
                    artifact =>
                        artifact.Id);

            var versionIds =
                artifactRows
                    .Select(
                        artifact =>
                            artifact
                                .CurrentFinalizedVersionId ??
                            artifact
                                .CurrentVersionId)
                    .Where(
                        id =>
                            id.HasValue)
                    .Select(
                        id =>
                            id!.Value)
                    .Distinct()
                    .ToArray();

            var versionRows =
                versionIds.Length == 0
                    ? Array.Empty<
                        ArtifactVersionProjectionSnapshot>()
                    : await db.Set<ArtifactVersion>()
                        .AsNoTracking()
                        .Where(
                            version =>
                                versionIds.Contains(
                                    version.Id))
                        .Select(
                            version =>
                                new ArtifactVersionProjectionSnapshot(
                                    version.Id,
                                    version.VersionNumber,
                                    version.CreatedBy,
                                    version.CreatedAtUtc,
                                    version.LifecycleState))
                        .ToArrayAsync(
                            cancellationToken);

            var versionById =
                versionRows.ToDictionary(
                    version =>
                        version.Id);

            artifacts =
                relationshipRows
                    .Select(
                        row =>
                        {
                            ArtifactProjectionSnapshot?
                                artifact =
                                    null;

                            if (
                                row.ArtifactId.HasValue &&
                                artifactById.TryGetValue(
                                    row.ArtifactId.Value,
                                    out var persistedArtifact)
                            )
                            {
                                artifact =
                                    persistedArtifact;
                            }

                            var currentVersionId =
                                artifact?
                                    .CurrentFinalizedVersionId ??
                                artifact?
                                    .CurrentVersionId;

                            ArtifactVersionProjectionSnapshot?
                                version =
                                    null;

                            if (
                                currentVersionId.HasValue &&
                                versionById.TryGetValue(
                                    currentVersionId.Value,
                                    out var persistedVersion)
                            )
                            {
                                version =
                                    persistedVersion;
                            }

                            return new
                                AssessmentObjectiveArtifactProjectionResult(
                                    row.RelationshipId,
                                    row.RequirementId,
                                    row.ArtifactId,
                                    artifact?.Name ??
                                        row.RequirementName,
                                    row.ArtifactType,
                                    row.RelationshipType,
                                    row.ReferenceMode,
                                    artifact is not null,
                                    version?.VersionNumber,
                                    artifact?.Status ??
                                        row.RequirementStatus,
                                    row.Source,
                                    version?.CreatedBy,
                                    version?.CreatedAtUtc ??
                                        row.SatisfiedAtUtc,
                                    artifact?.UpdatedAtUtc ??
                                        row.RequirementUpdatedAtUtc ??
                                        artifact?.CreatedAtUtc ??
                                        row.MaterializedAtUtc);
                        })
                    .ToArray();
        }

        if (canViewDocuments)
        {
            var documentRows =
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
                    select new
                    {
                        MappingId =
                            mapping.Id,

                        DocumentId =
                            document.Id,

                        MappingVersionId =
                            mapping.ManagedDocumentVersionId,

                        document.CurrentVersionId,

                        DefinitionVersionId =
                            document.ManagedDocumentDefinitionVersionId,

                        document.Title,

                        document.WorkflowState,

                        mapping.RelationshipType,

                        mapping.TargetStableKey,

                        mapping.PageStart,

                        mapping.PageEnd,

                        mapping.SectionAnchor,

                        document.BindingMode,

                        document.UpdatedAtUtc,

                        document.CreatedAtUtc,

                        document.ConcurrencyToken
                    }
                )
                .ToArrayAsync(
                    cancellationToken);

            var definitionVersionIds =
                documentRows
                    .Select(
                        row =>
                            row.DefinitionVersionId)
                    .Distinct()
                    .ToArray();

            var definitionVersions =
                definitionVersionIds.Length == 0
                    ? Array.Empty<
                        ManagedDocumentDefinitionProjectionSnapshot>()
                    : await db
                        .Set<
                            ManagedDocumentDefinitionVersion>()
                        .AsNoTracking()
                        .Where(
                            version =>
                                definitionVersionIds.Contains(
                                    version.Id))
                        .Select(
                            version =>
                                new ManagedDocumentDefinitionProjectionSnapshot(
                                    version.Id,
                                    version.ManagedDocumentDefinitionId,
                                    version.DocumentTypeKey))
                        .ToArrayAsync(
                            cancellationToken);

            var definitionVersionById =
                definitionVersions.ToDictionary(
                    version =>
                        version.Id);

            var definitionIds =
                definitionVersions
                    .Select(
                        version =>
                            version.ManagedDocumentDefinitionId)
                    .Distinct()
                    .ToArray();

            var definitions =
                definitionIds.Length == 0
                    ? Array.Empty<
                        ManagedDocumentOwnerProjectionSnapshot>()
                    : await db
                        .Set<ManagedDocumentDefinition>()
                        .AsNoTracking()
                        .Where(
                            definition =>
                                definitionIds.Contains(
                                    definition.Id) &&
                                !definition.IsArchived)
                        .Select(
                            definition =>
                                new ManagedDocumentOwnerProjectionSnapshot(
                                    definition.Id,
                                    definition.OwnerOrganizationId))
                        .ToArrayAsync(
                            cancellationToken);

            var definitionById =
                definitions.ToDictionary(
                    definition =>
                        definition.Id);

            var effectiveVersionIds =
                documentRows
                    .Select(
                        row =>
                            row.MappingVersionId ??
                            row.CurrentVersionId)
                    .Where(
                        id =>
                            id.HasValue)
                    .Select(
                        id =>
                            id!.Value)
                    .Distinct()
                    .ToArray();

            var managedVersions =
                effectiveVersionIds.Length == 0
                    ? Array.Empty<
                        ManagedDocumentVersionProjectionSnapshot>()
                    : await db
                        .Set<ManagedDocumentVersion>()
                        .AsNoTracking()
                        .Where(
                            version =>
                                effectiveVersionIds.Contains(
                                    version.Id))
                        .Select(
                            version =>
                                new ManagedDocumentVersionProjectionSnapshot(
                                    version.Id,
                                    version.VersionNumber))
                        .ToArrayAsync(
                            cancellationToken);

            var managedVersionById =
                managedVersions.ToDictionary(
                    version =>
                        version.Id);

            documentation =
                documentRows
                    .Select(
                        row =>
                        {
                            definitionVersionById
                                .TryGetValue(
                                    row.DefinitionVersionId,
                                    out var definitionVersion);

                            ManagedDocumentOwnerProjectionSnapshot?
                                definition =
                                    null;

                            if (
                                definitionVersion is not null
                            )
                            {
                                definitionById.TryGetValue(
                                    definitionVersion
                                        .ManagedDocumentDefinitionId,
                                    out definition);
                            }

                            var effectiveVersionId =
                                row.MappingVersionId ??
                                row.CurrentVersionId;

                            ManagedDocumentVersionProjectionSnapshot?
                                version =
                                    null;

                            if (
                                effectiveVersionId.HasValue
                            )
                            {
                                managedVersionById
                                    .TryGetValue(
                                        effectiveVersionId.Value,
                                        out version);
                            }

                            return new
                                AssessmentObjectiveDocumentProjectionResult(
                                    row.MappingId,
                                    row.DocumentId,
                                    row.MappingVersionId,
                                    row.Title,
                                    definitionVersion?
                                        .DocumentTypeKey ??
                                        ManagedDocumentTypes.General,
                                    definition?
                                        .OwnerOrganizationId,
                                    version?.VersionNumber,
                                    row.WorkflowState,
                                    row.RelationshipType,
                                    row.TargetStableKey,
                                    row.PageStart,
                                    row.PageEnd,
                                    row.SectionAnchor,
                                    row.BindingMode,
                                    row.UpdatedAtUtc ??
                                        row.CreatedAtUtc,
                                    row.ConcurrencyToken);
                        })
                    .ToArray();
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
                                finding.Statement,
                                finding.SeverityKey,
                                finding.LifecycleState,
                                finding.CreatedAtUtc,
                                finding.UpdatedAtUtc,
                                finding.ResolvedAtUtc,
                                finding.ClosedAtUtc,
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
                                    item.Description,
                                    item.Status,
                                    item.Priority,
                                    item.OwnerUserId,
                                    item.OwnerResourceRoleDefinitionId,
                                    item.StartAtUtc,
                                    item.DueAtUtc,
                                    item.CompletedAtUtc,
                                    item.CreatedAtUtc,
                                    item.UpdatedAtUtc,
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

    private sealed record
        ArtifactProjectionSnapshot(
            Guid Id,
            string Name,
            string Status,
            Guid? CurrentVersionId,
            Guid? CurrentFinalizedVersionId,
            DateTime CreatedAtUtc,
            DateTime? UpdatedAtUtc);

    private sealed record
        ArtifactVersionProjectionSnapshot(
            Guid Id,
            int VersionNumber,
            string? CreatedBy,
            DateTime CreatedAtUtc,
            string LifecycleState);

    private sealed record
        ManagedDocumentDefinitionProjectionSnapshot(
            Guid Id,
            Guid ManagedDocumentDefinitionId,
            string DocumentTypeKey);

    private sealed record
        ManagedDocumentOwnerProjectionSnapshot(
            Guid Id,
            Guid? OwnerOrganizationId);

    private sealed record
        ManagedDocumentVersionProjectionSnapshot(
            Guid Id,
            int VersionNumber);
}
