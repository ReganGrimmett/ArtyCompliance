using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Endpoints;

public static class FindingsPoamRelationshipReadEndpoints
{
    public static void
        MapFindingsPoamRelationshipReadEndpoints(
            this WebApplication app)
    {
        app.MapGet(
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/relationships",
                GetFindingRelationshipsAsync)
            .RequirePermission(
                ArtyPermissions.Finding.View);

        app.MapGet(
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/relationships",
                GetPoamRelationshipsAsync)
            .RequirePermission(
                ArtyPermissions.Poam.View);

        /*
         * Change Review stores LinkedWorkId as the canonical POA&M
         * item ID. GUI navigation is plan based, so resolve the
         * containing plan without changing stored lineage.
         */
        app.MapGet(
                "/api/organizations/{organizationId:guid}/poam/items/{itemId:guid}/route",
                GetPoamItemRouteAsync)
            .RequirePermission(
                ArtyPermissions.Poam.View);
    }

    private static async Task<IResult>
        GetFindingRelationshipsAsync(
            Guid organizationId,
            Guid findingId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var authority =
            await RequireComplianceTargetAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (authority.Failure is not null)
        {
            return authority.Failure;
        }

        var current =
            authority.Context!;

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var finding =
            await db.Set<AssessmentFinding>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            findingId,
                    cancellationToken);

        if (finding is null)
        {
            return NotFound(
                "Finding was not found.");
        }

        var tasks =
            current.Permissions.Contains(
                ArtyPermissions.Work.View)
                ? await (
                    from link in
                        db.Set<AssessmentWorkItemLink>()
                            .AsNoTracking()
                    join workItem in
                        db.Set<AssessmentWorkItem>()
                            .AsNoTracking()
                        on link.WorkItemId
                        equals workItem.Id
                    where
                        link.LinkType ==
                            WorkItemLinkTypes.Finding &&
                        link.TargetId ==
                            findingId &&
                        !link.IsRevoked
                    orderby
                        workItem.IsArchived,
                        workItem.WorkItemKey
                    select new
                        FindingsPoamTaskRelationship(
                            workItem.Id,
                            workItem.WorkItemKey,
                            workItem.Title,
                            workItem.Status,
                            workItem.Priority,
                            workItem.DueAtUtc,
                            workItem.IsArchived,
                            link.Id)
                )
                .ToArrayAsync(
                    cancellationToken)
                : [];

        var poams =
            current.Permissions.Contains(
                ArtyPermissions.Poam.View)
                ? await (
                    from item in
                        db.Set<AssessmentPoamItem>()
                            .AsNoTracking()
                    join plan in
                        db.Set<AssessmentPoamPlan>()
                            .AsNoTracking()
                        on item.PlanId
                        equals plan.Id
                    where
                        item.FindingId ==
                            findingId
                    orderby
                        plan.PlanKey,
                        item.SortOrder
                    select new
                        FindingPoamRelationship(
                            plan.Id,
                            plan.PlanKey,
                            plan.Title,
                            plan.Status,
                            plan.IsArchived,
                            item.Id,
                            item.Title,
                            item.Status,
                            item.IsArchived)
                )
                .ToArrayAsync(
                    cancellationToken)
                : [];

        var changeReviewRows =
            await db.Set<ComplianceChangeReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            organizationId &&
                        value.LinkedWorkKind ==
                            ComplianceOperationsLinkedWorkKinds
                                .Finding &&
                        value.LinkedWorkId ==
                            findingId)
                .OrderByDescending(
                    value =>
                        value.UpdatedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        var changeReviews =
            changeReviewRows
                .Where(
                    value =>
                        ComplianceOperationsPermissionCatalog
                            .CanAccessSubject(
                                current.Permissions,
                                P.ChangeReviews.View,
                                value.CategoryKey))
                .Select(
                    value =>
                        new FindingsPoamChangeReviewRelationship(
                            value.Id,
                            value.FriendlyNumber,
                            value.Title,
                            value.Status,
                            value.CategoryKey))
                .ToArray();

        var canViewDevices =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    current.Permissions,
                    P.Devices.View);

        var devices =
            canViewDevices
                ? await (
                    from link in
                        db.Set<AssessmentFindingLink>()
                            .AsNoTracking()
                    join device in
                        db.Set<ComplianceDevice>()
                            .AsNoTracking()
                        on link.TargetId
                        equals device.Id
                    where
                        link.FindingId ==
                            findingId &&
                        link.LinkType ==
                            ComplianceOperationsAutomationFindingContracts
                                .DeviceLinkType &&
                        device.TargetOrganizationId ==
                            organizationId
                    orderby
                        device.DisplayName
                    select new
                        FindingDeviceRelationship(
                            device.Id,
                            device.DisplayName,
                            device.HostName,
                            device.OperatingSystem,
                            link.RelationshipType,
                            link.Notes)
                )
                .ToArrayAsync(
                    cancellationToken)
                : [];

        return Results.Ok(
            new FindingRelationshipsResponse(
                organizationId,
                findingId,
                finding.AssessmentId,
                changeReviews,
                tasks,
                poams,
                devices));
    }

    private static async Task<IResult>
        GetPoamRelationshipsAsync(
            Guid organizationId,
            Guid planId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var authority =
            await RequireComplianceTargetAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (authority.Failure is not null)
        {
            return authority.Failure;
        }

        var current =
            authority.Context!;

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var plan =
            await db.Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            planId,
                    cancellationToken);

        if (plan is null)
        {
            return NotFound(
                "POA&M plan was not found.");
        }

        var planItems =
            await db.Set<AssessmentPoamItem>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.PlanId ==
                            planId)
                .OrderBy(
                    value =>
                        value.SortOrder)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var itemIds =
            planItems
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var findings =
            current.Permissions.Contains(
                ArtyPermissions.Finding.View)
                ? await (
                    from item in
                        db.Set<AssessmentPoamItem>()
                            .AsNoTracking()
                    join finding in
                        db.Set<AssessmentFinding>()
                            .AsNoTracking()
                        on item.FindingId
                        equals (Guid?)finding.Id
                    where
                        item.PlanId ==
                            planId &&
                        item.FindingId.HasValue
                    orderby
                        finding.ReferenceCode,
                        item.SortOrder
                    select new
                        PoamFindingRelationship(
                            finding.Id,
                            finding.ReferenceCode,
                            finding.Title,
                            finding.LifecycleState,
                            finding.SeverityKey,
                            finding.IsArchived,
                            item.Id,
                            item.Title,
                            item.Status)
                )
                .ToArrayAsync(
                    cancellationToken)
                : [];

        FindingsPoamTaskRelationship[] tasks = [];

        if (
            current.Permissions.Contains(
                ArtyPermissions.Work.View))
        {
            tasks =
                await (
                    from link in
                        db.Set<AssessmentWorkItemLink>()
                            .AsNoTracking()
                    join workItem in
                        db.Set<AssessmentWorkItem>()
                            .AsNoTracking()
                        on link.WorkItemId
                        equals workItem.Id
                    where
                        !link.IsRevoked &&
                        (
                            (
                                link.LinkType ==
                                    WorkItemLinkTypes.PoamPlan &&
                                link.TargetId ==
                                    planId
                            ) ||
                            (
                                link.LinkType ==
                                    WorkItemLinkTypes.PoamItem &&
                                itemIds.Contains(
                                    link.TargetId)
                            )
                        )
                    orderby
                        workItem.IsArchived,
                        workItem.WorkItemKey
                    select new
                        FindingsPoamTaskRelationship(
                            workItem.Id,
                            workItem.WorkItemKey,
                            workItem.Title,
                            workItem.Status,
                            workItem.Priority,
                            workItem.DueAtUtc,
                            workItem.IsArchived,
                            link.Id)
                )
                .ToArrayAsync(
                    cancellationToken);
        }

        ComplianceChangeReview[] changeReviewRows = [];

        if (itemIds.Length > 0)
        {
            changeReviewRows =
                await db.Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                organizationId &&
                            value.LinkedWorkKind ==
                                ComplianceOperationsLinkedWorkKinds
                                    .Poam &&
                            value.LinkedWorkId.HasValue &&
                            itemIds.Contains(
                                value.LinkedWorkId.Value))
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ToArrayAsync(
                        cancellationToken);
        }

        var changeReviews =
            changeReviewRows
                .Where(
                    value =>
                        ComplianceOperationsPermissionCatalog
                            .CanAccessSubject(
                                current.Permissions,
                                P.ChangeReviews.View,
                                value.CategoryKey))
                .Select(
                    value =>
                        new FindingsPoamChangeReviewRelationship(
                            value.Id,
                            value.FriendlyNumber,
                            value.Title,
                            value.Status,
                            value.CategoryKey))
                .ToArray();

        return Results.Ok(
            new PoamRelationshipsResponse(
                organizationId,
                planId,
                plan.AssessmentId,
                changeReviews,
                tasks,
                findings));
    }

    private static async Task<IResult>
        GetPoamItemRouteAsync(
            Guid organizationId,
            Guid itemId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var authority =
            await RequireComplianceTargetAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (authority.Failure is not null)
        {
            return authority.Failure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var route =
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
                    item.Id ==
                        itemId
                select new PoamItemRouteResponse(
                    item.Id,
                    plan.Id,
                    plan.PlanKey,
                    plan.Title,
                    plan.Status)
            )
            .SingleOrDefaultAsync(
                cancellationToken);

        return route is null
            ? NotFound(
                "POA&M item was not found.")
            : Results.Ok(
                route);
    }

    private static async Task<
        ComplianceRelationshipAuthority>
        RequireComplianceTargetAsync(
            Guid organizationId,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            return new(
                null,
                Results.Unauthorized());
        }

        var target =
            new ComplianceOperationsTarget(
                ComplianceOperationsTarget.Organization,
                organizationId);

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant ||
            !ComplianceOperationsTargetPolicy
                .CanUse(
                    current,
                    target,
                    current.Permissions) ||
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    current.Permissions,
                    P.Workspace.View))
        {
            return new(
                null,
                Results.Forbid());
        }

        return new(
            current,
            null);
    }

    private static IResult NotFound(
        string message) =>
        Results.NotFound(
            new
            {
                error =
                    message
            });

    private sealed record
        ComplianceRelationshipAuthority(
            ActiveSecurityContext? Context,
            IResult? Failure);
}

public sealed record FindingsPoamChangeReviewRelationship(
    Guid Id,
    string FriendlyNumber,
    string Title,
    string Status,
    string CategoryKey);

public sealed record FindingsPoamTaskRelationship(
    Guid Id,
    string WorkItemKey,
    string Title,
    string Status,
    string Priority,
    DateTime? DueAtUtc,
    bool IsArchived,
    Guid LinkId);

public sealed record FindingPoamRelationship(
    Guid PlanId,
    string PlanKey,
    string PlanTitle,
    string PlanStatus,
    bool PlanIsArchived,
    Guid ItemId,
    string ItemTitle,
    string ItemStatus,
    bool ItemIsArchived);

public sealed record PoamFindingRelationship(
    Guid FindingId,
    string ReferenceCode,
    string Title,
    string LifecycleState,
    string? SeverityKey,
    bool IsArchived,
    Guid PoamItemId,
    string PoamItemTitle,
    string PoamItemStatus);

public sealed record FindingDeviceRelationship(
    Guid DeviceId,
    string DisplayName,
    string? HostName,
    string? OperatingSystem,
    string RelationshipType,
    string? Notes);

public sealed record FindingRelationshipsResponse(
    Guid OrganizationId,
    Guid FindingId,
    Guid? AssessmentId,
    IReadOnlyList<FindingsPoamChangeReviewRelationship>
        ChangeReviews,
    IReadOnlyList<FindingsPoamTaskRelationship>
        Tasks,
    IReadOnlyList<FindingPoamRelationship>
        Poams,
    IReadOnlyList<FindingDeviceRelationship>
        Devices);

public sealed record PoamRelationshipsResponse(
    Guid OrganizationId,
    Guid PlanId,
    Guid AssessmentId,
    IReadOnlyList<FindingsPoamChangeReviewRelationship>
        ChangeReviews,
    IReadOnlyList<FindingsPoamTaskRelationship>
        Tasks,
    IReadOnlyList<PoamFindingRelationship>
        Findings);

public sealed record PoamItemRouteResponse(
    Guid ItemId,
    Guid PlanId,
    string PlanKey,
    string PlanTitle,
    string PlanStatus);
