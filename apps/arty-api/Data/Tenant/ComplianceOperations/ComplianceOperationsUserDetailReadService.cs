using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsUserDetailOverview(
    Guid Id,
    string DisplayName,
    string UserType,
    string Status,
    string ClassificationKey,
    string? Department,
    int Version,
    Guid ConcurrencyToken,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsUserDetailIdentity(
    string? UserPrincipalName,
    string? Email,
    DateTime? SourceCreatedAtUtc);

public sealed record ComplianceOperationsUserLicenseDetail(
    Guid Id,
    string SourceLicenseId,
    string? SkuId,
    string? SkuPartNumber,
    string? DisplayName,
    string State,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsUserGroupDetail(
    Guid GroupId,
    string DisplayName,
    string GroupType,
    string MembershipType,
    DateTime? AddedAtSourceUtc,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsUserPrivilegedAccessDetail(
    Guid AssignmentId,
    string RoleStableKey,
    string RoleDisplayName,
    string AssignmentState,
    string AssignmentPath,
    Guid? ComplianceGroupId,
    string? ScopeType,
    string? ScopeObjectId,
    string? ScopeDisplayName,
    bool IsPimAssignment,
    DateTime? AssignmentDateUtc,
    DateTime? ExpirationUtc);

public sealed record ComplianceOperationsUserDevicesSection(
    bool AssociationAvailable,
    string? UnavailableReason,
    IReadOnlyList<Guid> DeviceIds);

public sealed record ComplianceOperationsUserSharePointAccessDetail(
    Guid Id,
    string ResourceKind,
    string SourceResourceId,
    string? ResourceDisplayName,
    string PermissionSummaryJson,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsUserSignInActivity(
    DateTime? LastSignInAtUtc,
    DateTime? LastNonInteractiveSignInAtUtc,
    DateTime? SourceCreatedAtUtc);

public sealed record ComplianceOperationsUserChangeDetail(
    Guid Id,
    string FriendlyNumber,
    string ChangeType,
    string Title,
    string Status,
    DateTime? DueAtUtc,
    string? LinkedWorkKind,
    Guid? LinkedWorkId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsUserScheduledReviewDetail(
    Guid ItemId,
    Guid ScheduledReviewId,
    string? FriendlyNumber,
    string? Title,
    string? ReviewStatus,
    DateTime? ScheduledForUtc,
    DateTime? DueAtUtc,
    string Disposition,
    string? DispositionReason,
    DateTime? DispositionAtUtc,
    string? LinkedWorkKind,
    Guid? LinkedWorkId,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsUserLinkedWorkReference(
    string Kind,
    Guid Id,
    string AssociationSource,
    Guid AssociationSourceId);

public sealed record ComplianceOperationsUserClassificationHistoryDetail(
    Guid Id,
    string? PreviousClassificationKey,
    string ClassificationKey,
    string? Reason,
    Guid? ChangeReviewId,
    DateTime OccurredAtUtc);

public sealed record ComplianceOperationsUserSourceDetail(
    Guid BindingId,
    string SourceKey,
    string SourceAuthorityKey,
    string SourceObjectId,
    string BindingState,
    string? MatchMethod,
    int? MatchConfidence,
    DateTime? LatestSourceModifiedAtUtc,
    DateTime LatestObservedAtUtc,
    int Version){
    public ComplianceOperationsSourceDetailPresentation?
        Presentation { get; init; }
}

public sealed record ComplianceOperationsUserDetailResponse(
    ComplianceOperationsUserDetailOverview Overview,
    ComplianceOperationsUserDetailIdentity Identity,
    IReadOnlyList<ComplianceOperationsUserLicenseDetail> Licenses,
    IReadOnlyList<ComplianceOperationsUserGroupDetail>? Groups,
    IReadOnlyList<ComplianceOperationsUserPrivilegedAccessDetail>?
        PrivilegedAccess,
    ComplianceOperationsUserDevicesSection? Devices,
    IReadOnlyList<ComplianceOperationsUserSharePointAccessDetail>?
        SharePointAccess,
    ComplianceOperationsUserSignInActivity SignInActivity,
    IReadOnlyList<ComplianceOperationsUserChangeDetail>? Changes,
    IReadOnlyList<ComplianceOperationsUserScheduledReviewDetail>? Reviews,
    IReadOnlyList<ComplianceOperationsUserLinkedWorkReference> LinkedWork,
    IReadOnlyList<ComplianceOperationsUserClassificationHistoryDetail>
        History,
    IReadOnlyList<ComplianceOperationsUserSourceDetail>? SourceDetails);

public sealed class ComplianceOperationsUserDetailReadService
{
    public async Task<ComplianceOperationsUserDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid userId,
            IEnumerable<string> effectivePermissions,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(effectivePermissions);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (userId == Guid.Empty)
        {
            throw new ComplianceOperationsUsersReadException(
                400,
                "compliance.users.user_id_invalid",
                "A valid User identifier is required.");
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View))
        {
            throw new ComplianceOperationsUsersReadException(
                403,
                "compliance.users.permission_denied",
                "Users inventory view permission is required.");
        }

        var user =
            await db
                .Set<ComplianceUser>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            userId &&
                        !value.IsDeleted,
                    cancellationToken);

        if (user is null)
        {
            throw new ComplianceOperationsUsersReadException(
                404,
                "compliance.users.not_found",
                "The requested User was not found.");
        }

        var canViewGroups =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Groups.View);

        var canViewPrivilegedAccess =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.PrivilegedAccess.View);

        var canViewDevices =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Devices.View);

        var canViewSourceDetails =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.ViewSourceDetails);

        var canViewSourceHealth =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Sources.ViewHealth);
        var canViewChanges =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories.Users);

        var canViewReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories.Users);

        var licenses =
            (
                await db
                    .Set<ComplianceUserLicense>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceUserId ==
                                userId &&
                            value.IsCurrent)
                    .OrderBy(
                        value =>
                            value.SkuPartNumber)
                    .ThenBy(
                        value =>
                            value.SourceLicenseId)
                    .ThenBy(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .Select(
                value =>
                    new ComplianceOperationsUserLicenseDetail(
                        value.Id,
                        value.SourceLicenseId,
                        value.SkuId,
                        value.SkuPartNumber,
                        value.DisplayName ??
                            value.SkuPartNumber ??
                            value.SkuId ??
                            value.SourceLicenseId,
                        value.State,
                        value.LastObservedAtUtc))
            .ToArray();

        IReadOnlyList<ComplianceOperationsUserGroupDetail>? groups =
            null;

        if (canViewGroups)
        {
            var memberships =
                await db
                    .Set<ComplianceGroupMembership>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.MemberKind ==
                                ComplianceOperationsPrincipalKinds.User &&
                            value.MemberCanonicalId ==
                                userId &&
                            value.IsCurrent)
                    .OrderBy(
                        value =>
                            value.ComplianceGroupId)
                    .ThenBy(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            var groupIds =
                memberships
                    .Select(
                        value =>
                            value.ComplianceGroupId)
                    .Distinct()
                    .ToArray();

            var groupMap =
                groupIds.Length == 0
                    ? new Dictionary<Guid, ComplianceGroup>()
                    : (
                        await db
                            .Set<ComplianceGroup>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    groupIds.Contains(
                                        value.Id) &&
                                    !value.IsDeleted)
                            .ToArrayAsync(
                                cancellationToken)
                    )
                    .ToDictionary(
                        value =>
                            value.Id);

            groups =
                memberships
                    .Where(
                        membership =>
                            groupMap.ContainsKey(
                                membership.ComplianceGroupId))
                    .Select(
                        membership =>
                        {
                            var group =
                                groupMap[
                                    membership.ComplianceGroupId];

                            return new ComplianceOperationsUserGroupDetail(
                                group.Id,
                                group.DisplayName,
                                group.GroupType,
                                membership.MembershipType,
                                membership.AddedAtSourceUtc,
                                membership.LastObservedAtUtc);
                        })
                    .OrderBy(
                        value =>
                            value.DisplayName,
                        StringComparer.OrdinalIgnoreCase)
                    .ThenBy(
                        value =>
                            value.GroupId)
                    .ToArray();
        }

        IReadOnlyList<
            ComplianceOperationsUserPrivilegedAccessDetail>?
            privilegedAccess =
            null;

        if (canViewPrivilegedAccess)
        {
            privilegedAccess =
                (
                    await db
                        .Set<CompliancePrivilegedAssignment>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.ComplianceUserId ==
                                    userId &&
                                value.IsCurrent)
                        .OrderBy(
                            value =>
                                value.RoleDisplayName)
                        .ThenBy(
                            value =>
                                value.RoleStableKey)
                        .ThenBy(
                            value =>
                                value.Id)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .Select(
                    value =>
                        new
                            ComplianceOperationsUserPrivilegedAccessDetail(
                                value.Id,
                                value.RoleStableKey,
                                value.RoleDisplayName,
                                value.AssignmentState,
                                value.AssignmentPath,
                                value.ComplianceGroupId,
                                value.ScopeType,
                                value.ScopeObjectId,
                                value.ScopeDisplayName,
                                value.IsPimAssignment,
                                value.AssignmentDateUtc,
                                value.ExpirationUtc))
                .ToArray();
        }

        ComplianceOperationsUserDevicesSection? devices =
            null;

        if (canViewDevices)
        {
            /*
             * The current canonical Compliance Operations model does not
             * persist a User -> Device assignment/ownership relationship.
             * Do not infer identity from names, UPNs, observations, or
             * source authority. Surface the absence explicitly.
             */
            devices =
                new(
                    false,
                    "CanonicalUserDeviceAssociationUnavailable",
                    []);
        }

        IReadOnlyList<
            ComplianceOperationsUserSharePointAccessDetail>?
            sharePointAccess =
            null;

        IReadOnlyList<ComplianceOperationsUserSourceDetail>?
            sourceDetails =
            null;

        if (canViewSourceDetails)
        {
            sharePointAccess =
                (
                    await db
                        .Set<ComplianceSharePointAccessRelationship>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.PrincipalKind ==
                                    ComplianceOperationsPrincipalKinds.User &&
                                value.PrincipalCanonicalId ==
                                    userId &&
                                value.IsCurrent)
                        .OrderBy(
                            value =>
                                value.ResourceDisplayName)
                        .ThenBy(
                            value =>
                                value.SourceResourceId)
                        .ThenBy(
                            value =>
                                value.Id)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .Select(
                    value =>
                        new
                            ComplianceOperationsUserSharePointAccessDetail(
                                value.Id,
                                value.ResourceKind,
                                value.SourceResourceId,
                                value.ResourceDisplayName,
                                value.PermissionSummaryJson,
                                value.FirstObservedAtUtc,
                                value.LastObservedAtUtc))
                .ToArray();

            sourceDetails =
                (
                    await db
                        .Set<ComplianceSourceBinding>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds.User &&
                                value.CanonicalObjectId ==
                                    userId)
                        .OrderBy(
                            value =>
                                value.SourceKey)
                        .ThenBy(
                            value =>
                                value.SourceAuthorityKey)
                        .ThenBy(
                            value =>
                                value.SourceObjectId)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .Select(
                    value =>
                        new ComplianceOperationsUserSourceDetail(
                            value.Id,
                            value.SourceKey,
                            value.SourceAuthorityKey,
                            value.SourceObjectId,
                            value.BindingState,
                            value.MatchMethod,
                            value.MatchConfidence,
                            value.LatestSourceModifiedAtUtc,
                            value.LatestObservedAtUtc,
                            value.Version))
                .ToArray();
        }

        // STEP240OBR32EB_USER_SOURCE_PRESENTATION
        if (sourceDetails is not null)
        {
            var sourceHealth =
                await ComplianceOperationsSourceDetailProjection
                    .LoadHealthAsync(
                        db,
                        targetOrganizationId,
                        sourceDetails.Select(
                            value =>
                                new ComplianceOperationsSourceAuthority(
                                    value.SourceKey,
                                    value.SourceAuthorityKey)),
                        canViewSourceHealth,
                        cancellationToken);

            sourceDetails =
                sourceDetails
                    .Select(
                        value =>
                            value with
                            {
                                Presentation =
                                    ComplianceOperationsSourceDetailProjection
                                        .Create(
                                            value.SourceKey,
                                            value.SourceAuthorityKey,
                                            user.DisplayName,
                                            ComplianceOperationsSourceObjectKinds
                                                .User,
                                            value.BindingState,
                                            value.LatestObservedAtUtc,
                                            canViewSourceHealth,
                                            sourceHealth)
                            })
                    .ToArray();
        }
        ComplianceChangeReview[] changeRows =
            [];

        IReadOnlyList<ComplianceOperationsUserChangeDetail>?
            changes =
            null;

        if (canViewChanges)
        {
            changeRows =
                await db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories.Users &&
                            value.SubjectObjectId ==
                                userId)
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            changes =
                changeRows
                    .Select(
                        value =>
                            new ComplianceOperationsUserChangeDetail(
                                value.Id,
                                value.FriendlyNumber,
                                value.ChangeType,
                                value.Title,
                                value.Status,
                                value.DueAtUtc,
                                value.LinkedWorkKind,
                                value.LinkedWorkId,
                                value.CreatedAtUtc,
                                value.UpdatedAtUtc))
                    .ToArray();
        }

        ComplianceScheduledReviewItem[] reviewItems =
            [];

        IReadOnlyList<
            ComplianceOperationsUserScheduledReviewDetail>?
            reviews =
            null;

        if (canViewReviews)
        {
            reviewItems =
                await db
                    .Set<ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SubjectKind ==
                                ComplianceScheduledReviewSubjectKinds.User &&
                            value.SubjectObjectId ==
                                userId)
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            var scheduledReviewIds =
                reviewItems
                    .Select(
                        value =>
                            value.ScheduledReviewId)
                    .Distinct()
                    .ToArray();

            var scheduledReviewMap =
                scheduledReviewIds.Length == 0
                    ? new Dictionary<
                        Guid,
                        ComplianceScheduledReview>()
                    : (
                        await db
                            .Set<ComplianceScheduledReview>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    scheduledReviewIds.Contains(
                                        value.Id))
                            .ToArrayAsync(
                                cancellationToken)
                    )
                    .ToDictionary(
                        value =>
                            value.Id);

            reviews =
                reviewItems
                    .Select(
                        item =>
                        {
                            scheduledReviewMap.TryGetValue(
                                item.ScheduledReviewId,
                                out var review);

                            return new
                                ComplianceOperationsUserScheduledReviewDetail(
                                    item.Id,
                                    item.ScheduledReviewId,
                                    review?.FriendlyNumber,
                                    review?.Title,
                                    review?.Status,
                                    review?.ScheduledForUtc,
                                    review?.DueAtUtc,
                                    item.Disposition,
                                    item.DispositionReason,
                                    item.DispositionAtUtc,
                                    item.LinkedWorkKind,
                                    item.LinkedWorkId,
                                    item.UpdatedAtUtc);
                        })
                    .ToArray();
        }

        var linkedWork =
            changeRows
                .Where(
                    value =>
                        value.LinkedWorkKind is not null &&
                        value.LinkedWorkId.HasValue &&
                        CanViewLinkedWork(
                            permissions,
                            value.LinkedWorkKind))
                .Select(
                    value =>
                        new ComplianceOperationsUserLinkedWorkReference(
                            value.LinkedWorkKind!,
                            value.LinkedWorkId!.Value,
                            "ChangeReview",
                            value.Id))
                .Concat(
                    reviewItems
                        .Where(
                            value =>
                                value.LinkedWorkKind is not null &&
                                value.LinkedWorkId.HasValue &&
                                CanViewLinkedWork(
                                    permissions,
                                    value.LinkedWorkKind))
                        .Select(
                            value =>
                                new
                                    ComplianceOperationsUserLinkedWorkReference(
                                        value.LinkedWorkKind!,
                                        value.LinkedWorkId!.Value,
                                        "ScheduledReview",
                                        value.Id)))
                .DistinctBy(
                    value =>
                        new
                        {
                            value.Kind,
                            value.Id,
                            value.AssociationSource,
                            value.AssociationSourceId
                        })
                .OrderBy(
                    value =>
                        value.Kind,
                    StringComparer.Ordinal)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArray();

        var history =
            (
                await db
                    .Set<ComplianceUserClassificationHistory>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceUserId ==
                                userId)
                    .OrderByDescending(
                        value =>
                            value.OccurredAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .Select(
                value =>
                    new
                        ComplianceOperationsUserClassificationHistoryDetail(
                            value.Id,
                            value.PreviousClassificationKey,
                            value.ClassificationKey,
                            value.Reason,
                            value.ChangeReviewId,
                            value.OccurredAtUtc))
            .ToArray();

        return new(
            new(
                user.Id,
                user.DisplayName,
                user.UserType,
                user.Status,
                user.ClassificationKey,
                user.Department,
                user.Version,
                user.ConcurrencyToken,
                user.FirstObservedAtUtc,
                user.LastObservedAtUtc,
                user.UpdatedAtUtc),
            new(
                user.UserPrincipalName,
                user.Email,
                user.SourceCreatedAtUtc),
            licenses,
            groups,
            privilegedAccess,
            devices,
            sharePointAccess,
            new(
                user.LastSignInAtUtc,
                user.LastNonInteractiveSignInAtUtc,
                user.SourceCreatedAtUtc),
            changes,
            reviews,
            linkedWork,
            history,
            sourceDetails);
    }

    private static bool CanViewLinkedWork(
        IReadOnlySet<string> permissions,
        string kind)
    {
        var requiredPermission =
            kind switch
            {
                ComplianceOperationsLinkedWorkKinds.Task =>
                    ArtyPermissions.Work.View,

                ComplianceOperationsLinkedWorkKinds.Finding =>
                    ArtyPermissions.Finding.View,

                ComplianceOperationsLinkedWorkKinds.Poam =>
                    ArtyPermissions.Poam.View,

                _ =>
                    null
            };

        return
            requiredPermission is not null &&
            permissions.Contains(
                requiredPermission);
    }
}
