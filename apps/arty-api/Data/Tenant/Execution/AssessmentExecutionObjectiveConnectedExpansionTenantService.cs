using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class
    AssessmentExecutionTenantService
{
    private const string
        ObjectiveDiscussionEmptyState =
            "No Discussion is provided for this Objective.";

    private const string
        ObjectiveFurtherDiscussionEmptyState =
            "No Further Discussion is provided for this Objective.";

    public async Task<
        AssessmentObjectiveConnectedCapabilitiesResult>
        GetObjectiveConnectedCapabilitiesAsync(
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

        return new(
            current.Permissions.Contains(
                ArtyPermissions.Artifact.View),
            current.Permissions.Contains(
                ArtyPermissions.Document.View),
            current.Permissions.Contains(
                ArtyPermissions.Finding.View),
            current.Permissions.Contains(
                ArtyPermissions.Finding.Create),
            current.Permissions.Contains(
                ArtyPermissions.Poam.View),
            current.Permissions.Contains(
                ArtyPermissions.Poam.Manage),
            current.Permissions.Contains(
                ArtyPermissions.Work.View),
            current.Permissions.Contains(
                ArtyPermissions.Work.Create),
            current.Permissions.Contains(
                ArtyPermissions.Work.Assign),
            current.Permissions.Contains(
                ArtyPermissions
                    .AssessmentObjective
                    .ViewHistory));
    }

    public async Task<
        AssessmentObjectiveDiscussionResult>
        GetObjectiveDiscussionAsync(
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

        /*
         * Step 234D contract discovery confirmed that
         * the current canonical framework persistence
         * has no Discussion/FurtherDiscussion fields.
         *
         * Do not manufacture content or repurpose
         * AssessmentProcedureGuidance as Discussion.
         */
        return new(
            SourceAvailable: false,
            Discussion: null,
            FurtherDiscussion: null,
            DiscussionEmptyState:
                ObjectiveDiscussionEmptyState,
            FurtherDiscussionEmptyState:
                ObjectiveFurtherDiscussionEmptyState,
            EmptyState:
                ObjectiveFurtherDiscussionEmptyState);
    }

    public async Task<
        IReadOnlyList<
            AssessmentObjectivePoamProjectionResult>>
        GetObjectivePoamAsync(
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

        RequireObjectivePermission(
            current,
            ArtyPermissions.Poam.View);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        var findingIds =
            await db.Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    finding =>
                        finding.AssessmentId ==
                            assessmentId &&
                        finding
                            .AssessmentFrameworkNodeId ==
                            assessmentNodeId &&
                        !finding.IsArchived)
                .Select(
                    finding =>
                        finding.Id)
                .ToArrayAsync(
                    cancellationToken);

        var canViewFindingIdentity =
            current.Permissions.Contains(
                ArtyPermissions.Finding.View);

        return await (
                from item in
                    db.Set<AssessmentPoamItem>()
                        .AsNoTracking()
                join plan in
                    db.Set<AssessmentPoamPlan>()
                        .AsNoTracking()
                    on item.PlanId
                    equals plan.Id
                where
                    plan.AssessmentId ==
                        assessmentId &&
                    !plan.IsArchived &&
                    !item.IsArchived &&
                    (
                        item.AssessmentFrameworkNodeId ==
                            assessmentNodeId ||
                        (
                            item.FindingId.HasValue &&
                            findingIds.Contains(
                                item.FindingId.Value)
                        )
                    )
                orderby
                    plan.PlanKey,
                    item.SortOrder,
                    item.CreatedAtUtc,
                    item.Id
                select
                    new AssessmentObjectivePoamProjectionResult(
                        plan.Id,
                        plan.PlanKey,
                        plan.Title,
                        plan.Status,
                        item.Id,
                        canViewFindingIdentity
                            ? item.FindingId
                            : null,
                        assessmentNodeId,
                        item.RequirementStableKey,
                        item.Title,
                        item.Deficiency,
                        item.RemediationPlan,
                        item.Status,
                        item.EligibilityState,
                        item.EligibilityReasonCode,
                        item.ResponsibleUserId,
                        item.ResponsibleParty,
                        item.TargetCompletionDateUtc,
                        item.ActualCompletionDateUtc,
                        item.UpdatedAtUtc,
                        item.ConcurrencyToken)
            )
            .ToArrayAsync(
                cancellationToken);
    }

    public async Task<AssessmentFindingResult>
        CreateObjectiveFindingAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CreateAssessmentObjectiveFindingRequest
                request,
            FindingTenantService findingService,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        ArgumentNullException.ThrowIfNull(
            findingService);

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

        RequireObjectivePermission(
            current,
            ArtyPermissions.Finding.Create);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        try
        {
            return await findingService.CreateAsync(
                db,
                organizationId,
                new CreateAssessmentFindingRequest(
                    assessmentId,
                    assessmentNodeId,
                    request.ReferenceCode,
                    request.FindingTypeKey,
                    request.Title,
                    request.Statement,
                    request.Impact,
                    request.Recommendation,
                    request.SeverityKey,
                    request.SourceType,
                    request.SourceReference),
                cancellationToken);
        }
        catch (FindingTenantException exception)
        {
            throw new AssessmentExecutionTenantException(
                exception.StatusCode,
                exception.Message,
                exception);
        }
    }

    public async Task<PoamItemResult>
        CreateObjectivePoamItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            Guid planId,
            CreateAssessmentObjectivePoamItemRequest
                request,
            PoamTenantService poamService,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        ArgumentNullException.ThrowIfNull(
            poamService);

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

        /*
         * Existing canonical POA&M item endpoint uses
         * Poam.Manage for item creation. Preserve that
         * permission contract here.
         */
        RequireObjectivePermission(
            current,
            ArtyPermissions.Poam.Manage);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        var plan =
            await db.Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    candidate =>
                        candidate.Id ==
                            planId &&
                        candidate.AssessmentId ==
                            assessmentId &&
                        !candidate.IsArchived,
                    cancellationToken);

        if (plan is null)
        {
            throw ObjectiveValidation(
                "The selected POA&M plan is not available in this Assessment.");
        }

        if (request.FindingId.HasValue)
        {
            var findingBelongsToObjective =
                await db.Set<AssessmentFinding>()
                    .AsNoTracking()
                    .AnyAsync(
                        finding =>
                            finding.Id ==
                                request
                                    .FindingId
                                    .Value &&
                            finding.AssessmentId ==
                                assessmentId &&
                            finding
                                .AssessmentFrameworkNodeId ==
                                assessmentNodeId &&
                            !finding.IsArchived,
                        cancellationToken);

            if (!findingBelongsToObjective)
            {
                throw ObjectiveValidation(
                    "The selected Finding is not linked to this Objective.");
            }
        }

        string? requirementStableKey =
            null;

        if (
            context.Node
                .ParentAssessmentNodeId
                .HasValue
        )
        {
            requirementStableKey =
                await db.Set<
                        AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .Where(
                        parent =>
                            parent.Id ==
                                context.Node
                                    .ParentAssessmentNodeId
                                    .Value &&
                            parent.AssessmentId ==
                                assessmentId)
                    .Select(
                        parent =>
                            parent.NodeKey)
                    .SingleOrDefaultAsync(
                        cancellationToken);
        }

        try
        {
            return await poamService.CreateItemAsync(
                db,
                organizationId,
                planId,
                new CreatePoamItemRequest(
                    request
                        .ExpectedPlanConcurrencyToken,
                    request.FindingId,
                    assessmentNodeId,
                    requirementStableKey,
                    request.Title,
                    request.Deficiency,
                    request.RemediationPlan,
                    request.ResponsibleUserId,
                    request.ResponsibleParty,
                    request.TargetCompletionDateUtc,
                    request.SortOrder),
                cancellationToken);
        }
        catch (PoamTenantException exception)
        {
            throw new AssessmentExecutionTenantException(
                exception.StatusCode,
                exception.Message,
                exception);
        }
    }

    public async Task<
        AssessmentObjectiveTaskCreateResult>
        CreateObjectiveTaskAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CreateAssessmentObjectiveTaskRequest
                request,
            WorkManagementTenantService workService,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        ArgumentNullException.ThrowIfNull(
            workService);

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

        RequireObjectivePermission(
            current,
            ArtyPermissions.Work.Create);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        var key =
            string.IsNullOrWhiteSpace(
                request.WorkItemKey)
                ? $"TASK-{Guid.NewGuid():N}"
                    .Substring(
                        0,
                        17)
                    .ToUpperInvariant()
                : request.WorkItemKey.Trim();

        IDbContextTransaction? transaction =
            null;

        if (db.Database.IsRelational())
        {
            transaction =
                await db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            WorkItemResult created;

            try
            {
                created =
                    await workService
                        .CreateWorkItemAsync(
                            db,
                            organizationId,
                            new CreateWorkItemRequest(
                                assessmentId,
                                key,
                                request.Title,
                                request.Description,
                                request.Priority,
                                request.OwnerUserId,
                                request
                                    .OwnerResourceRoleDefinitionId,
                                request.StartAtUtc,
                                request.DueAtUtc),
                            cancellationToken);
            }
            catch (
                WorkManagementTenantException
                    exception)
            {
                throw new
                    AssessmentExecutionTenantException(
                        exception.StatusCode,
                        exception.Message,
                        exception);
            }

            AssessmentWorkItemLink link;

            try
            {
                link =
                    await workService.AddLinkAsync(
                        db,
                        organizationId,
                        created.WorkItemId,
                        new CreateWorkItemLinkRequest(
                            created.ConcurrencyToken,
                            WorkItemLinkTypes
                                .AssessmentNode,
                            assessmentNodeId,
                            TargetVersionId: null,
                            TargetStableKey:
                                context.Node.NodeKey),
                        cancellationToken);
            }
            catch (
                WorkManagementTenantException
                    exception)
            {
                throw new
                    AssessmentExecutionTenantException(
                        exception.StatusCode,
                        exception.Message,
                        exception);
            }

            var persisted =
                await db.Set<AssessmentWorkItem>()
                    .AsNoTracking()
                    .SingleAsync(
                        item =>
                            item.Id ==
                                created.WorkItemId &&
                            item.AssessmentId ==
                                assessmentId,
                        cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return new(
                persisted.Id,
                assessmentNodeId,
                link.Id,
                persisted.WorkItemKey,
                persisted.Title,
                persisted.Status,
                persisted.Priority,
                persisted.OwnerUserId,
                persisted.DueAtUtc,
                persisted.ConcurrencyToken);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<
        IReadOnlyList<
            AssessmentObjectiveAggregateHistoryItemResult>>
        GetObjectiveAggregateHistoryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            int limit = 200,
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
                .ViewHistory);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        var maximum =
            Math.Clamp(
                limit,
                1,
                500);

        var history =
            new List<
                AssessmentObjectiveAggregateHistoryItemResult>();

        var operational =
            await db.Set<
                    AssessmentObjectiveOperationalRevision>()
                .AsNoTracking()
                .Where(
                    revision =>
                        revision.AssessmentId ==
                            assessmentId &&
                        revision
                            .AssessmentFrameworkNodeId ==
                            assessmentNodeId)
                .OrderByDescending(
                    revision =>
                        revision.OccurredAtUtc)
                .Take(maximum)
                .Select(
                    revision =>
                        new AssessmentObjectiveAggregateHistoryItemResult(
                            revision.Id,
                            "Objective",
                            "AssessmentObjective",
                            assessmentNodeId,
                            revision.EventType,
                            revision.BeforeJson,
                            revision.AfterJson,
                            null,
                            revision.ChangedByUserId,
                            revision.ActorOrganizationId,
                            revision.TargetOrganizationId,
                            revision.AccessPath,
                            revision.Designation,
                            revision.AccessGrantId,
                            revision.OccurredAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        history.AddRange(
            operational);

        var findingIds =
            await db.Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    finding =>
                        finding.AssessmentId ==
                            assessmentId &&
                        finding
                            .AssessmentFrameworkNodeId ==
                            assessmentNodeId &&
                        !finding.IsArchived)
                .Select(
                    finding =>
                        finding.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            findingIds.Length > 0 &&
            current.Permissions.Contains(
                ArtyPermissions.Finding.View)
        )
        {
            var findingHistory =
                await db.Set<
                        AssessmentFindingHistory>()
                    .AsNoTracking()
                    .Where(
                        item =>
                            findingIds.Contains(
                                item.FindingId))
                    .OrderByDescending(
                        item =>
                            item.CreatedAtUtc)
                    .Take(maximum)
                    .Select(
                        item =>
                            new AssessmentObjectiveAggregateHistoryItemResult(
                                item.Id,
                                "Finding",
                                "Finding",
                                item.FindingId,
                                item.Action,
                                item.FromState,
                                item.SnapshotJson,
                                item.DetailJson,
                                item.ActorUserId,
                                item.ActorOrganizationId,
                                item.TargetOrganizationId,
                                item.AccessPath,
                                item.Designation,
                                item.AccessGrantId,
                                item.CreatedAtUtc))
                    .ToArrayAsync(
                        cancellationToken);

            history.AddRange(
                findingHistory);
        }

        var poamItems =
            await (
                from item in
                    db.Set<AssessmentPoamItem>()
                        .AsNoTracking()
                join plan in
                    db.Set<AssessmentPoamPlan>()
                        .AsNoTracking()
                    on item.PlanId
                    equals plan.Id
                where
                    plan.AssessmentId ==
                        assessmentId &&
                    !plan.IsArchived &&
                    !item.IsArchived &&
                    (
                        item.AssessmentFrameworkNodeId ==
                            assessmentNodeId ||
                        (
                            item.FindingId.HasValue &&
                            findingIds.Contains(
                                item.FindingId.Value)
                        )
                    )
                select new
                {
                    item.Id,
                    item.PlanId
                }
            )
            .ToArrayAsync(
                cancellationToken);

        if (
            poamItems.Length > 0 &&
            current.Permissions.Contains(
                ArtyPermissions.Poam.View)
        )
        {
            var poamItemIds =
                poamItems
                    .Select(
                        item =>
                            item.Id)
                    .Distinct()
                    .ToArray();

            var poamPlanIds =
                poamItems
                    .Select(
                        item =>
                            item.PlanId)
                    .Distinct()
                    .ToArray();

            var poamHistory =
                await db.Set<
                        AssessmentPoamHistory>()
                    .AsNoTracking()
                    .Where(
                        item =>
                            poamPlanIds.Contains(
                                item.PlanId) &&
                            item.EntityType ==
                                "Item" &&
                            poamItemIds.Contains(
                                item.EntityId))
                    .OrderByDescending(
                        item =>
                            item.CreatedAtUtc)
                    .Take(maximum)
                    .Select(
                        item =>
                            new AssessmentObjectiveAggregateHistoryItemResult(
                                item.Id,
                                "POA&M",
                                item.EntityType,
                                item.EntityId,
                                item.Action,
                                null,
                                item.SnapshotJson,
                                item.DetailJson,
                                item.ActorUserId,
                                item.ActorOrganizationId,
                                item.TargetOrganizationId,
                                item.AccessPath,
                                item.Designation,
                                item.AccessGrantId,
                                item.CreatedAtUtc))
                    .ToArrayAsync(
                        cancellationToken);

            history.AddRange(
                poamHistory);
        }

        /*
         * Step 234D.1S.E.3F.5E.3
         *
         * Objective History intentionally resolves both active
         * and revoked canonical AssessmentNode work-item links.
         *
         * Revocation ends the live Tasks association but must
         * not erase the historical LinkCreated/LinkRevoked and
         * task activity that occurred while this Objective was
         * the canonical relationship target.
         *
         * The live Objective Tasks projection remains
         * active-link-only in the connected workspace service.
         */
        var workItemIds =
            await db.Set<
                    AssessmentWorkItemLink>()
                .AsNoTracking()
                .Where(
                    link =>
                        link.LinkType ==
                            WorkItemLinkTypes
                                .AssessmentNode &&
                        link.TargetId ==
                            assessmentNodeId)
                .Select(
                    link =>
                        link.WorkItemId)
                .Distinct()
                .ToArrayAsync(
                    cancellationToken);

        if (
            workItemIds.Length > 0 &&
            current.Permissions.Contains(
                ArtyPermissions.Work.View)
        )
        {
            var workHistory =
                await db.Set<
                        AssessmentWorkItemHistory>()
                    .AsNoTracking()
                    .Where(
                        item =>
                            workItemIds.Contains(
                                item.WorkItemId))
                    .OrderByDescending(
                        item =>
                            item.CreatedAtUtc)
                    .Take(maximum)
                    .Select(
                        item =>
                            new AssessmentObjectiveAggregateHistoryItemResult(
                                item.Id,
                                "Task",
                                "WorkItem",
                                item.WorkItemId,
                                item.Action,
                                null,
                                item.SnapshotJson,
                                item.DetailJson,
                                item.ActorUserId,
                                item.ActorOrganizationId,
                                item.TargetOrganizationId,
                                item.AccessPath,
                                item.Designation,
                                item.AccessGrantId,
                                item.CreatedAtUtc))
                    .ToArrayAsync(
                        cancellationToken);

            history.AddRange(
                workHistory);
        }

        if (
            current.Permissions.Contains(
                ArtyPermissions.Document.View)
        )
        {
            var mappings =
                await db.Set<
                        ManagedDocumentMapping>()
                    .AsNoTracking()
                    .Where(
                        mapping =>
                            mapping.TargetType ==
                                AssessmentNodeDocumentTargetType &&
                            mapping.TargetId ==
                                assessmentNodeId)
                    .Select(
                        mapping =>
                            new
                            {
                                mapping.Id,
                                mapping.ManagedDocumentId
                            })
                    .ToArrayAsync(
                        cancellationToken);

            if (mappings.Length > 0)
            {
                var mappingIds =
                    mappings
                        .Select(
                            mapping =>
                                mapping.Id)
                        .ToArray();

                var documentIds =
                    mappings
                        .Select(
                            mapping =>
                                mapping.ManagedDocumentId)
                        .Distinct()
                        .ToArray();

                var documentHistory =
                    await db.Set<
                            ManagedDocumentRegistryAuditEvent>()
                        .AsNoTracking()
                        .Where(
                            item =>
                                (
                                    item.EntityType ==
                                        "ManagedDocumentMapping" &&
                                    mappingIds.Contains(
                                        item.EntityId)
                                ) ||
                                (
                                    item.ManagedDocumentId
                                        .HasValue &&
                                    documentIds.Contains(
                                        item.ManagedDocumentId
                                            .Value)
                                ))
                        .OrderByDescending(
                            item =>
                                item.CreatedAtUtc)
                        .Take(maximum)
                        .Select(
                            item =>
                                new AssessmentObjectiveAggregateHistoryItemResult(
                                    item.Id,
                                    "Documentation",
                                    item.EntityType,
                                    item.EntityId,
                                    item.Action,
                                    item.FromState,
                                    item.ToState,
                                    item.DetailJson,
                                    item.ActorUserId,
                                    item.ActorOrganizationId,
                                    item.TargetOrganizationId,
                                    item.AccessPath,
                                    null,
                                    item.AccessGrantId,
                                    item.CreatedAtUtc))
                        .ToArrayAsync(
                            cancellationToken);

                history.AddRange(
                    documentHistory);
            }
        }

        if (
            current.Permissions.Contains(
                ArtyPermissions.Artifact.View)
        )
        {
                        var artifactRequirementIds =
                await db.Set<
                        AssessmentArtifactRelationship>()
                    .AsNoTracking()
                    .Where(
                        relationship =>
                            relationship.AssessmentId ==
                                assessmentId &&
                            relationship.LogicalNodeId ==
                                context.Node.LogicalNodeId)
                    .Select(
                        relationship =>
                            relationship
                                .AssessmentArtifactRequirementId)
                    .Distinct()
                    .ToArrayAsync(
                        cancellationToken);

            /*
             * Step 234D.1S.E.3F.5E.4
             *
             * Objective History is rooted in the immutable
             * Objective-to-Artifact-Requirement relationship.
             *
             * Current Artifact associations remain part of the
             * live projection, while durable version bindings
             * preserve historical Artifact discovery after a
             * requirement is rebound or otherwise advances.
             *
             * Do not infer historical Objective linkage only
             * from AssessmentArtifactRequirement.ArtifactId.
             */
            var currentArtifactIds =
                artifactRequirementIds.Length == 0
                    ? Array.Empty<Guid>()
                    : await db.Set<
                            AssessmentArtifactRequirement>()
                        .AsNoTracking()
                        .Where(
                            requirement =>
                                requirement.AssessmentId ==
                                    assessmentId &&
                                artifactRequirementIds.Contains(
                                    requirement.Id) &&
                                requirement.ArtifactId
                                    .HasValue)
                        .Select(
                            requirement =>
                                requirement.ArtifactId!
                                    .Value)
                        .Distinct()
                        .ToArrayAsync(
                            cancellationToken);

            var boundArtifactIds =
                artifactRequirementIds.Length == 0
                    ? Array.Empty<Guid>()
                    : await db.Set<
                            AssessmentArtifactVersionBinding>()
                        .AsNoTracking()
                        .Where(
                            binding =>
                                binding.AssessmentId ==
                                    assessmentId &&
                                binding
                                    .AssessmentArtifactRequirementId
                                    .HasValue &&
                                artifactRequirementIds.Contains(
                                    binding
                                        .AssessmentArtifactRequirementId
                                        .Value))
                        .Select(
                            binding =>
                                binding.ArtifactId)
                        .Distinct()
                        .ToArrayAsync(
                            cancellationToken);

            var artifactIds =
                currentArtifactIds
                    .Concat(
                        boundArtifactIds)
                    .Distinct()
                    .ToArray();
if (artifactIds.Length > 0)
            {
                var lifecycle =
                    await db.Set<
                            ArtifactLifecycleEvent>()
                        .AsNoTracking()
                        .Where(
                            item =>
                                item.AssessmentId ==
                                    assessmentId &&
                                artifactIds.Contains(
                                    item.ArtifactId))
                        .OrderByDescending(
                            item =>
                                item.OccurredAtUtc)
                        .Take(maximum)
                        .Select(
                            item =>
                                new AssessmentObjectiveAggregateHistoryItemResult(
                                    item.Id,
                                    "Artifact",
                                    "Artifact",
                                    item.ArtifactId,
                                    item.EventType,
                                    item.PreviousState,
                                    item.NewState,
                                    item.MetadataJson,
                                    item.UserId,
                                    item.ActorOrganizationId,
                                    organizationId,
                                    item.AccessPath,
                                    item.Designation,
                                    item.AccessGrantId,
                                    item.OccurredAtUtc))
                        .ToArrayAsync(
                            cancellationToken);

                history.AddRange(
                    lifecycle);

                var governance =
                    await db.Set<
                            ArtifactEvidenceGovernanceAuditEvent>()
                        .AsNoTracking()
                        .Where(
                            item =>
                                item.AssessmentId ==
                                    assessmentId &&
                                item.ArtifactId
                                    .HasValue &&
                                artifactIds.Contains(
                                    item.ArtifactId
                                        .Value))
                        .OrderByDescending(
                            item =>
                                item.OccurredAtUtc)
                        .Take(maximum)
                        .Select(
                            item =>
                                new AssessmentObjectiveAggregateHistoryItemResult(
                                    item.Id,
                                    "Artifact Governance",
                                    "Artifact",
                                    item.ArtifactId!.Value,
                                    item.EventType,
                                    null,
                                    null,
                                    item.DetailsJson,
                                    item.UserId,
                                    item.ActorOrganizationId,
                                    item.TargetOrganizationId,
                                    item.AccessPath,
                                    item.Designation,
                                    item.AccessGrantId,
                                    item.OccurredAtUtc))
                        .ToArrayAsync(
                            cancellationToken);

                history.AddRange(
                    governance);
            }
        }

        return history
            .OrderByDescending(
                item =>
                    item.OccurredAtUtc)
            .ThenByDescending(
                item =>
                    item.Id)
            .Take(maximum)
            .ToArray();
    }
}
