using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceOperationsOverviewAssetSummary(
        int? TotalUsers,
        int? DistinctPrivilegedUsers,
        int? TotalDevices,
        IReadOnlyList<
            ComplianceOperationsInventoryOperatingSystemSummary>?
            OperatingSystems,
        int? TotalSoftwareProducts,
        int? ConfirmedServiceAccounts,
        int? CandidateServiceAccounts);

public sealed record
    ComplianceOperationsOverviewChangeReviewAlert(
        int PendingCount,
        DateTime? OldestPendingAtUtc,
        IReadOnlyList<
            ComplianceOperationsInventoryChangeReviewCategorySummary>
            Categories,
        bool CanApprove,
        bool CanDecline,
        bool CanBulkApprove);

public sealed record
    ComplianceOperationsOverviewFindingsSummary(
        int ActiveCount,
        int ClosedCount,
        int AutomatedActiveCount,
        int AssignedActiveCount);

public sealed record
    ComplianceOperationsOverviewPoamSummary(
        int ActivePlanCount,
        int ActiveItemCount,
        int OverdueItemCount,
        int ClosedItemCount,
        DateTime? NextTargetCompletionAtUtc);

public sealed record
    ComplianceOperationsOverviewVulnerabilitySummary(
        bool IsAvailable,
        string State,
        string Message);

public sealed record
    ComplianceOperationsOverviewCapabilities(
        bool CanViewFindings,
        bool CanViewPoam,
        bool CanViewVulnerability,
        bool CanApproveChanges,
        bool CanDeclineChanges,
        bool CanBulkApproveChanges);

public sealed record
    ComplianceOperationsOverviewResponse(
        DateTime EvaluatedAtUtc,
        DateTime? CurrentAsOfUtc,
        ComplianceOperationsOverviewAssetSummary Assets,
        ComplianceOperationsInventoryOverviewProjection Inventory,
        ComplianceOperationsOverviewChangeReviewAlert?
            ChangeReviewAlert,
        ComplianceOperationsOverviewFindingsSummary? Findings,
        ComplianceOperationsOverviewPoamSummary? Poam,
        ComplianceOperationsOverviewVulnerabilitySummary?
            Vulnerability,
        ComplianceOperationsOverviewCapabilities Capabilities);

public static class
    ComplianceOperationsOverviewVulnerabilityStates
{
    public const string Deferred =
        "Deferred";

    public const string DeferredMessage =
        "The Vulnerability Management surface is authorized, but canonical vulnerability ingestion and read projections are not available in the current backend foundation.";
}

/*
 * Target-tenant projection for the Compliance Operations home page.
 *
 * The Asset Inventory portion delegates to the canonical Step 240HA
 * projection. This class intentionally does not reproduce inventory
 * queries or inventory authorization rules.
 *
 * Findings and POA&M use their existing Arty permissions and canonical
 * tenant records. Vulnerability Management remains an explicit deferred
 * shell because no canonical vulnerability datastore exists yet.
 */
public sealed class
    ComplianceOperationsOverviewTenantReadService
{
    public async Task<
            ComplianceOperationsOverviewResponse>
        ProjectAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            effectivePermissions);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (evaluatedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Compliance Operations overview evaluation time must be UTC.",
                nameof(evaluatedAtUtc));
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Inventory.ViewOverview))
        {
            throw new UnauthorizedAccessException(
                "Compliance Operations inventory overview permission is required.");
        }

        /*
         * Reuse the canonical Inventory Overview projection instead of
         * maintaining a second set of user/device/software/service-account
         * queries for the Compliance Operations home page.
         */
        var inventory =
            await new
                    ComplianceOperationsInventoryOverviewReadService()
                .ProjectAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    evaluatedAtUtc,
                    cancellationToken);

        var canViewFindings =
            permissions.Contains(
                ArtyPermissions.Finding.View);

        var canViewPoam =
            permissions.Contains(
                ArtyPermissions.Poam.View);

        var canViewVulnerability =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Vulnerability.ViewShell);

        var canApproveChanges =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ChangeReviews.Approve);

        var canDeclineChanges =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ChangeReviews.Decline);

        var canBulkApproveChanges =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ChangeReviews.BulkApprove);

        var assets =
            new ComplianceOperationsOverviewAssetSummary(
                inventory.Users?
                    .TotalUsers,
                inventory.PrivilegedUsers?
                    .DistinctPrivilegedUsers,
                inventory.Devices?
                    .TotalDevices,
                inventory.Devices?
                    .OperatingSystems,
                inventory.Software?
                    .TotalProducts,
                inventory.ServiceAccounts?
                    .ConfirmedServiceAccounts,
                inventory.ServiceAccounts?
                    .CandidateServiceAccounts);

        var changeReviewAlert =
            inventory.ChangeReviews is null
                ? null
                : new
                    ComplianceOperationsOverviewChangeReviewAlert(
                        inventory.ChangeReviews
                            .PendingCount,
                        inventory.ChangeReviews
                            .OldestPendingAtUtc,
                        inventory.ChangeReviews
                            .Categories,
                        canApproveChanges,
                        canDeclineChanges,
                        canBulkApproveChanges);

        var findings =
            canViewFindings
                ? await ProjectFindingsAsync(
                    db,
                    cancellationToken)
                : null;

        var poam =
            canViewPoam
                ? await ProjectPoamAsync(
                    db,
                    evaluatedAtUtc,
                    cancellationToken)
                : null;

        /*
         * Do not manufacture vulnerability counts from software,
         * Defender device inventory or Finding rows. Until a canonical
         * vulnerability model exists, the authorized surface explicitly
         * reports its deferred state.
         */
        var vulnerability =
            canViewVulnerability
                ? new
                    ComplianceOperationsOverviewVulnerabilitySummary(
                        false,
                        ComplianceOperationsOverviewVulnerabilityStates
                            .Deferred,
                        ComplianceOperationsOverviewVulnerabilityStates
                            .DeferredMessage)
                : null;

        return new(
            evaluatedAtUtc,
            inventory.CurrentAsOfUtc,
            assets,
            inventory,
            changeReviewAlert,
            findings,
            poam,
            vulnerability,
            new(
                canViewFindings,
                canViewPoam,
                canViewVulnerability,
                canApproveChanges,
                canDeclineChanges,
                canBulkApproveChanges));
    }

    private static async Task<
            ComplianceOperationsOverviewFindingsSummary>
        ProjectFindingsAsync(
            TenantDbContext db,
            CancellationToken cancellationToken)
    {
        /*
         * The resolved TenantDbContext is the dedicated authoritative
         * database for the already-authorized target Organization.
         */
        var query =
            db
                .Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsArchived);

        var activeCount =
            await query.CountAsync(
                value =>
                    value.LifecycleState !=
                    FindingLifecycleStates.Closed,
                cancellationToken);

        var closedCount =
            await query.CountAsync(
                value =>
                    value.LifecycleState ==
                    FindingLifecycleStates.Closed,
                cancellationToken);

        var automatedActiveCount =
            await query.CountAsync(
                value =>
                    value.LifecycleState !=
                        FindingLifecycleStates.Closed &&
                    value.AssessmentId == null &&
                    value.SourceType ==
                        ComplianceOperationsAutomationFindingContracts
                            .SourceType,
                cancellationToken);

        var assignedActiveCount =
            await query.CountAsync(
                value =>
                    value.LifecycleState !=
                        FindingLifecycleStates.Closed &&
                    value.AssignedPrincipalKind !=
                        null,
                cancellationToken);

        return new(
            activeCount,
            closedCount,
            automatedActiveCount,
            assignedActiveCount);
    }

    private static async Task<
            ComplianceOperationsOverviewPoamSummary>
        ProjectPoamAsync(
            TenantDbContext db,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        /*
         * POA&M plans and items reside in the same dedicated target
         * database. Plan/item joins prevent archived plans from leaking
         * their child items into the active portfolio summary.
         */
        var planQuery =
            db
                .Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsArchived);

        var activePlanCount =
            await planQuery.CountAsync(
                value =>
                    value.Status !=
                    PoamPlanStates.Closed,
                cancellationToken);

        var itemQuery =
            from item in
                db
                    .Set<AssessmentPoamItem>()
                    .AsNoTracking()
            join plan in planQuery
                on item.PlanId
                equals plan.Id
            where
                !item.IsArchived
            select item;

        var activeItemCount =
            await itemQuery.CountAsync(
                value =>
                    value.Status !=
                    PoamItemStates.Closed,
                cancellationToken);

        var overdueItemCount =
            await itemQuery.CountAsync(
                value =>
                    value.Status !=
                        PoamItemStates.Closed &&
                    value.TargetCompletionDateUtc
                        .HasValue &&
                    value.TargetCompletionDateUtc
                        .Value <
                        evaluatedAtUtc,
                cancellationToken);

        var closedItemCount =
            await itemQuery.CountAsync(
                value =>
                    value.Status ==
                    PoamItemStates.Closed,
                cancellationToken);

        var nextTargetCompletionAtUtc =
            await itemQuery
                .Where(
                    value =>
                        value.Status !=
                            PoamItemStates.Closed &&
                        value.TargetCompletionDateUtc
                            .HasValue &&
                        value.TargetCompletionDateUtc
                            .Value >=
                            evaluatedAtUtc)
                .OrderBy(
                    value =>
                        value.TargetCompletionDateUtc)
                .Select(
                    value =>
                        value.TargetCompletionDateUtc)
                .FirstOrDefaultAsync(
                    cancellationToken);

        return new(
            activePlanCount,
            activeItemCount,
            overdueItemCount,
            closedItemCount,
            nextTargetCompletionAtUtc);
    }
}

/*
 * API boundary service.
 *
 * Live control-plane authority is resolved before the dedicated tenant
 * database is opened. ProviderSelf, Organization, delegated provider,
 * external-grant ceilings, current memberships and canonical authority
 * therefore remain governed by ComplianceOperationsAccessService.
 */
public sealed class
    ComplianceOperationsOverviewReadService
{
    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsOverviewReadService(
        ComplianceOperationsAccessService access,
        TenantDbContextResolver resolver)
    {
        _access =
            access ??
            throw new ArgumentNullException(
                nameof(access));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));
    }

    public async Task<
            ComplianceOperationsOverviewResponse>
        GetAsync(
            ComplianceOperationsTarget target,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            target);

        var access =
            await _access.RequireAsync(
                target,
                P.Inventory.ViewOverview,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new
                ComplianceOperationsOverviewTenantReadService()
            .ProjectAsync(
                db,
                target.Id,
                access.SecurityContext.Permissions,
                DateTime.UtcNow,
                cancellationToken);
    }
}