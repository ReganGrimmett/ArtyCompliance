using System.Text.Json;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ApproveComplianceChangeReviewCommand(
        Guid TargetOrganizationId,
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string? Reason);

public sealed record
    DeclineComplianceChangeReviewCommand(
        Guid TargetOrganizationId,
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string Reason,
        string LinkedWorkKind,
        Guid LinkedWorkId);

public sealed record
    ResolveComplianceChangeReviewCommand(
        Guid TargetOrganizationId,
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string? Reason);

public sealed record
    AssociateComplianceChangeReviewRemediationCommand(
        Guid TargetOrganizationId,
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string LinkedWorkKind,
        Guid LinkedWorkId);

public sealed record
    ManageComplianceChangeReviewSupportCaseCommand(
        Guid TargetOrganizationId,
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string? SupportCaseReference,
        string? SupportCaseUrl);

public sealed record
    BulkApproveComplianceChangeReviewItemCommand(
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string? Reason);

public sealed record
    BulkApproveComplianceChangeReviewsCommand(
        Guid TargetOrganizationId,
        IReadOnlyList<
            BulkApproveComplianceChangeReviewItemCommand>
            Items);

public sealed record
    BulkApproveComplianceChangeReviewItemResult(
        Guid ChangeReviewId,
        bool Succeeded,
        ComplianceChangeReviewLifecycleResult? Review,
        int? ErrorStatusCode,
        string? ErrorCode,
        string? Error);

public sealed record
    BulkApproveComplianceChangeReviewsResult(
        int RequestedCount,
        int SucceededCount,
        int FailedCount,
        IReadOnlyList<
            BulkApproveComplianceChangeReviewItemResult>
            Items);
public sealed record
    ComplianceChangeReviewLifecycleResult(
        Guid ChangeReviewId,
        string FriendlyNumber,
        string Status,
        Guid ConcurrencyToken,
        DateTime UpdatedAtUtc,
        DateTime? ResolvedAtUtc,
        Guid? AssignedReviewerUserId,
        string? LinkedWorkKind,
        Guid? LinkedWorkId,
        string? SupportCaseReference,
        string? SupportCaseUrl);

public sealed class
    ComplianceOperationsChangeReviewLifecycleException
    : Exception
{
    public ComplianceOperationsChangeReviewLifecycleException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public ComplianceOperationsChangeReviewLifecycleException(
        int statusCode,
        string code,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class
    ComplianceOperationsChangeReviewLifecycleService
{
    private const int MaximumReasonLength =
        4000;
    private const int MaximumBulkApprovalItems =
        100;

    private const int MaximumSupportCaseReferenceLength =
        500;

    private const int MaximumSupportCaseUrlLength =
        2000;

    private readonly ICurrentSecurityContext
        _securityContext;

    public ComplianceOperationsChangeReviewLifecycleService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    // STEP240ECD2_VIEW_EVENT_IDEMPOTENCY
    public async Task<
        ComplianceChangeReviewLifecycleResult>
        RecordViewedAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid changeReviewId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        var authorized =
            await RequireReviewAsync(
                db,
                targetOrganizationId,
                changeReviewId,
                P.ChangeReviews.View,
                cancellationToken);

        var alreadyRecorded =
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            authorized.Review.TargetOrganizationId &&
                        value.ChangeReviewId ==
                            authorized.Review.Id &&
                        value.EventType ==
                            ComplianceOperationsChangeReviewEventTypes
                                .Viewed &&
                        value.UserId ==
                            authorized.Current.UserId &&
                        value.ActorOrganizationId ==
                            authorized.Current.ActorOrganizationId &&
                        value.AccessGrantId ==
                            authorized.Current.AccessGrantId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var notificationChanged =
            await MarkOwnNotificationReadAsync(
                db,
                authorized.Review,
                authorized.Current.UserId,
                now,
                cancellationToken);

        if (!alreadyRecorded)
        {
            AddEvent(
                db,
                authorized.Review,
                authorized.Current,
                ComplianceOperationsChangeReviewEventTypes
                    .Viewed,
                reason:
                    null,
                details:
                    new
                    {
                        status =
                            authorized.Review.Status
                    },
                now);
        }

        if (
            !alreadyRecorded ||
            notificationChanged)
        {
            await SaveAsync(
                db,
                cancellationToken);
        }

        return Project(
            authorized.Review);
    }
    public async Task<
        ComplianceChangeReviewLifecycleResult>
        ApproveAsync(
            TenantDbContext db,
            ApproveComplianceChangeReviewCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireCommandIdentity(
            command.TargetOrganizationId,
            command.ChangeReviewId);

        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ChangeReviewId,
                P.ChangeReviews.Approve,
                cancellationToken);

        RequirePending(
            authorized.Review);

        RequireConcurrency(
            authorized.Review,
            command.ExpectedConcurrencyToken);

        var reason =
            OptionalReason(
                command.Reason);

        var now =
            DateTime.UtcNow;

        authorized.Review.Status =
            ComplianceOperationsChangeReviewStatuses
                .Approved;

        authorized.Review.DecisionReason =
            reason;

        authorized.Review.DecidedByUserId =
            authorized.Current.UserId;

        authorized.Review.DecidedAtUtc =
            now;

        /*
         * Approved alerts are resolved by the decision itself.
         * Status remains Approved so the governance decision remains
         * explicit while ResolvedAtUtc records operational closure.
         */
        authorized.Review.ResolvedAtUtc =
            now;

        Touch(
            authorized.Review,
            now);

        AddEvent(
            db,
            authorized.Review,
            authorized.Current,
            ComplianceOperationsChangeReviewEventTypes
                .Approved,
            reason,
            new
            {
                previousStatus =
                    ComplianceOperationsChangeReviewStatuses
                        .Pending,

                newStatus =
                    ComplianceOperationsChangeReviewStatuses
                        .Approved
            },
            now);

        AddEvent(
            db,
            authorized.Review,
            authorized.Current,
            ComplianceOperationsChangeReviewEventTypes
                .Resolved,
            reason,
            new
            {
                resolution =
                    ComplianceOperationsChangeReviewStatuses
                        .Approved
            },
            now);

        await WithdrawNotificationsAsync(
            db,
            authorized.Review,
            now,
            cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            authorized.Review);
    }

    public async Task<
        ComplianceChangeReviewLifecycleResult>
        DeclineAsync(
            TenantDbContext db,
            DeclineComplianceChangeReviewCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireCommandIdentity(
            command.TargetOrganizationId,
            command.ChangeReviewId);

        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ChangeReviewId,
                P.ChangeReviews.Decline,
                cancellationToken);

        RequirePending(
            authorized.Review);

        RequireConcurrency(
            authorized.Review,
            command.ExpectedConcurrencyToken);

        var reason =
            RequiredReason(
                command.Reason);

        var linkedWorkKind =
            NormalizeLinkedWorkKind(
                command.LinkedWorkKind);

        if (command.LinkedWorkId == Guid.Empty)
        {
            throw Validation(
                "change-review.linked-work.required",
                "Declining a Change Review requires a linked remediation record.");
        }

        // STEP240EDB_DECLINE_REMEDIATION_PERMISSION
        RequireRemediationViewPermission(
            authorized.Current,
            linkedWorkKind);
        await RequireOpenRemediationAsync(
            db,
            linkedWorkKind,
            command.LinkedWorkId,
            cancellationToken);

        var now =
            DateTime.UtcNow;

        var linkChanged =
            false;

        if (
            authorized.Review.LinkedWorkKind is null &&
            !authorized.Review.LinkedWorkId.HasValue)
        {
            authorized.Review.LinkedWorkKind =
                linkedWorkKind;

            authorized.Review.LinkedWorkId =
                command.LinkedWorkId;

            linkChanged =
                true;
        }
        else if (
            !string.Equals(
                authorized.Review.LinkedWorkKind,
                linkedWorkKind,
                StringComparison.Ordinal) ||
            authorized.Review.LinkedWorkId !=
                command.LinkedWorkId)
        {
            throw Conflict(
                "change-review.linked-work.conflict",
                "The Change Review is already associated with a different remediation record.");
        }

        if (linkChanged)
        {
            AddEvent(
                db,
                authorized.Review,
                authorized.Current,
                ComplianceOperationsChangeReviewEventTypes
                    .LinkedWorkAssociated,
                reason:
                    null,
                details:
                    new
                    {
                        linkedWorkKind,
                        linkedWorkId =
                            command.LinkedWorkId
                    },
                now);
        }

        authorized.Review.Status =
            ComplianceOperationsChangeReviewStatuses
                .Declined;

        authorized.Review.DecisionReason =
            reason;

        authorized.Review.DecidedByUserId =
            authorized.Current.UserId;

        authorized.Review.DecidedAtUtc =
            now;

        authorized.Review.ResolvedAtUtc =
            null;

        Touch(
            authorized.Review,
            now);

        AddEvent(
            db,
            authorized.Review,
            authorized.Current,
            ComplianceOperationsChangeReviewEventTypes
                .Declined,
            reason,
            new
            {
                previousStatus =
                    ComplianceOperationsChangeReviewStatuses
                        .Pending,

                newStatus =
                    ComplianceOperationsChangeReviewStatuses
                        .Declined,

                linkedWorkKind,

                linkedWorkId =
                    command.LinkedWorkId
            },
            now);

        await WithdrawNotificationsAsync(
            db,
            authorized.Review,
            now,
            cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            authorized.Review);
    }

    public async Task<
        ComplianceChangeReviewLifecycleResult>
        ResolveAsync(
            TenantDbContext db,
            ResolveComplianceChangeReviewCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireCommandIdentity(
            command.TargetOrganizationId,
            command.ChangeReviewId);

        /*
         * There is deliberately no parallel Resolve permission.
         * Resolution is the closeout phase of the declined-remediation
         * decision and therefore retains ChangeReviews.Decline
         * authorization plus the subject-level ReviewChanges ceiling.
         */
        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ChangeReviewId,
                P.ChangeReviews.Decline,
                cancellationToken);

        RequireConcurrency(
            authorized.Review,
            command.ExpectedConcurrencyToken);

        if (
            !string.Equals(
                authorized.Review.Status,
                ComplianceOperationsChangeReviewStatuses
                    .Declined,
                StringComparison.Ordinal) ||
            authorized.Review.ResolvedAtUtc.HasValue)
        {
            throw Conflict(
                "change-review.resolve.invalid-state",
                "Only an unresolved declined Change Review can be resolved.");
        }

        if (
            string.IsNullOrWhiteSpace(
                authorized.Review.LinkedWorkKind) ||
            !authorized.Review.LinkedWorkId.HasValue ||
            authorized.Review.LinkedWorkId.Value ==
                Guid.Empty)
        {
            throw Conflict(
                "change-review.resolve.remediation-required",
                "A declined Change Review cannot be resolved without linked remediation.");
        }

        var linkedWorkKind =
            NormalizeLinkedWorkKind(
                authorized.Review.LinkedWorkKind);

        // STEP240EDB_RESOLVE_REMEDIATION_PERMISSION
        RequireRemediationViewPermission(
            authorized.Current,
            linkedWorkKind);
        await RequireClosedRemediationAsync(
            db,
            linkedWorkKind,
            authorized.Review.LinkedWorkId.Value,
            cancellationToken);

        var reason =
            OptionalReason(
                command.Reason);

        var now =
            DateTime.UtcNow;

        authorized.Review.Status =
            ComplianceOperationsChangeReviewStatuses
                .Resolved;

        authorized.Review.ResolvedAtUtc =
            now;

        Touch(
            authorized.Review,
            now);

        AddEvent(
            db,
            authorized.Review,
            authorized.Current,
            ComplianceOperationsChangeReviewEventTypes
                .Resolved,
            reason,
            new
            {
                previousStatus =
                    ComplianceOperationsChangeReviewStatuses
                        .Declined,

                newStatus =
                    ComplianceOperationsChangeReviewStatuses
                        .Resolved,

                linkedWorkKind,

                linkedWorkId =
                    authorized.Review.LinkedWorkId
            },
            now);

        await WithdrawNotificationsAsync(
            db,
            authorized.Review,
            now,
            cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            authorized.Review);
    }

    // STEP240EDB_BULK_APPROVAL
    public async Task<
        BulkApproveComplianceChangeReviewsResult>
        BulkApproveAsync(
            TenantDbContext db,
            BulkApproveComplianceChangeReviewsCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        if (command.TargetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "change-review.bulk.target-required",
                "A target Organization is required.");
        }

        if (
            command.Items is null ||
            command.Items.Count == 0)
        {
            throw Validation(
                "change-review.bulk.items-required",
                "Bulk approval requires at least one Change Review.");
        }

        if (
            command.Items.Count >
            MaximumBulkApprovalItems)
        {
            throw Validation(
                "change-review.bulk.too-many-items",
                $"Bulk approval cannot exceed {MaximumBulkApprovalItems} Change Reviews per request.");
        }

        // STEP240EDD2_DUPLICATE_BULK_ID_GUARD
        var duplicateReviewId =
            command.Items
                .GroupBy(
                    item =>
                        item.ChangeReviewId)
                .FirstOrDefault(
                    group =>
                        group.Count() > 1)?
                .Key;

        if (duplicateReviewId.HasValue)
        {
            throw Validation(
                "change-review.bulk.duplicate-item",
                $"Change Review '{duplicateReviewId.Value:D}' appears more than once in the bulk request.");
        }
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status401Unauthorized,
                    "change-review.security.context-required",
                    "An active security context is required.");
        }

        var target =
            new ComplianceOperationsTarget(
                ComplianceOperationsTarget.Organization,
                command.TargetOrganizationId);

        if (
            !ComplianceOperationsTargetPolicy
                .CanOperate(
                    current,
                    target,
                    current.Permissions,
                    P.ChangeReviews.BulkApprove))
        {
            throw Forbidden(
                "change-review.bulk.security.target-denied",
                "The active security context is not authorized for bulk Change Review approval.");
        }

        var results =
            new List<
                BulkApproveComplianceChangeReviewItemResult>(
                    command.Items.Count);

        var succeeded =
            0;

        foreach (var item in command.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var review =
                    await ApproveAsync(
                        db,
                        new ApproveComplianceChangeReviewCommand(
                            command.TargetOrganizationId,
                            item.ChangeReviewId,
                            item.ExpectedConcurrencyToken,
                            item.Reason),
                        cancellationToken);

                results.Add(
                    new
                        BulkApproveComplianceChangeReviewItemResult(
                            item.ChangeReviewId,
                            Succeeded:
                                true,
                            Review:
                                review,
                            ErrorStatusCode:
                                null,
                            ErrorCode:
                                null,
                            Error:
                                null));

                succeeded++;
            }
            catch (
                ComplianceOperationsChangeReviewLifecycleException
                    exception)
            {
                results.Add(
                    new
                        BulkApproveComplianceChangeReviewItemResult(
                            item.ChangeReviewId,
                            Succeeded:
                                false,
                            Review:
                                null,
                            ErrorStatusCode:
                                exception.StatusCode,
                            ErrorCode:
                                exception.Code,
                            Error:
                                exception.Message));
            }
            finally
            {
                /*
                 * Every item is its own persistence decision.
                 * A failed/stale item cannot leave tracked mutation
                 * state that affects a later item in the same batch.
                 */
                db.ChangeTracker.Clear();
            }
        }

        return new(
            RequestedCount:
                command.Items.Count,
            SucceededCount:
                succeeded,
            FailedCount:
                command.Items.Count -
                succeeded,
            Items:
                results.AsReadOnly());
    }

    // STEP240EDB_REMEDIATION_ASSOCIATION
    public async Task<
        ComplianceChangeReviewLifecycleResult>
        AssociateRemediationAsync(
            TenantDbContext db,
            AssociateComplianceChangeReviewRemediationCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ChangeReviewId,
                P.ChangeReviews.Decline,
                cancellationToken);

        RequireConcurrency(
            authorized.Review,
            command.ExpectedConcurrencyToken);

        var pending =
            string.Equals(
                authorized.Review.Status,
                ComplianceOperationsChangeReviewStatuses
                    .Pending,
                StringComparison.Ordinal);

        var declined =
            string.Equals(
                authorized.Review.Status,
                ComplianceOperationsChangeReviewStatuses
                    .Declined,
                StringComparison.Ordinal) &&
            !authorized.Review.ResolvedAtUtc.HasValue;

        if (!pending && !declined)
        {
            throw Conflict(
                "change-review.linked-work.invalid-state",
                "Remediation can be associated only with a pending or unresolved declined Change Review.");
        }

        var linkedWorkKind =
            NormalizeLinkedWorkKind(
                command.LinkedWorkKind);

        if (command.LinkedWorkId == Guid.Empty)
        {
            throw Validation(
                "change-review.linked-work.required",
                "A remediation record identifier is required.");
        }

        RequireRemediationViewPermission(
            authorized.Current,
            linkedWorkKind);

        await RequireOpenRemediationAsync(
            db,
            linkedWorkKind,
            command.LinkedWorkId,
            cancellationToken);

        var hasExisting =
            !string.IsNullOrWhiteSpace(
                authorized.Review.LinkedWorkKind) ||
            authorized.Review.LinkedWorkId.HasValue;

        var sameExisting =
            hasExisting &&
            string.Equals(
                authorized.Review.LinkedWorkKind,
                linkedWorkKind,
                StringComparison.Ordinal) &&
            authorized.Review.LinkedWorkId ==
                command.LinkedWorkId;

        if (sameExisting)
        {
            return Project(
                authorized.Review);
        }

        if (declined && hasExisting)
        {
            throw Conflict(
                "change-review.linked-work.conflict",
                "A declined Change Review cannot replace its remediation association.");
        }

        var previousLinkedWorkKind =
            authorized.Review.LinkedWorkKind;

        var previousLinkedWorkId =
            authorized.Review.LinkedWorkId;

        var now =
            DateTime.UtcNow;

        authorized.Review.LinkedWorkKind =
            linkedWorkKind;

        authorized.Review.LinkedWorkId =
            command.LinkedWorkId;

        Touch(
            authorized.Review,
            now);

        AddEvent(
            db,
            authorized.Review,
            authorized.Current,
            ComplianceOperationsChangeReviewEventTypes
                .LinkedWorkAssociated,
            reason:
                null,
            details:
                new
                {
                    previousLinkedWorkKind,
                    previousLinkedWorkId,
                    linkedWorkKind,
                    linkedWorkId =
                        command.LinkedWorkId
                },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            authorized.Review);
    }

    // STEP240EDB_SUPPORT_CASE_MANAGEMENT
    public async Task<
        ComplianceChangeReviewLifecycleResult>
        ManageSupportCaseAsync(
            TenantDbContext db,
            ManageComplianceChangeReviewSupportCaseCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ChangeReviewId,
                P.ChangeReviews.ManageSupportCase,
                cancellationToken);

        RequireConcurrency(
            authorized.Review,
            command.ExpectedConcurrencyToken);

        var supportCaseReference =
            NormalizeOptionalText(
                command.SupportCaseReference,
                MaximumSupportCaseReferenceLength,
                "change-review.support-case.reference-too-long",
                "Support case reference");

        var supportCaseUrl =
            NormalizeSupportCaseUrl(
                command.SupportCaseUrl);

        if (
            string.Equals(
                authorized.Review.SupportCaseReference,
                supportCaseReference,
                StringComparison.Ordinal) &&
            string.Equals(
                authorized.Review.SupportCaseUrl,
                supportCaseUrl,
                StringComparison.Ordinal))
        {
            return Project(
                authorized.Review);
        }

        var previousSupportCaseReference =
            authorized.Review.SupportCaseReference;

        var previousSupportCaseUrl =
            authorized.Review.SupportCaseUrl;

        var now =
            DateTime.UtcNow;

        authorized.Review.SupportCaseReference =
            supportCaseReference;

        authorized.Review.SupportCaseUrl =
            supportCaseUrl;

        Touch(
            authorized.Review,
            now);

        AddEvent(
            db,
            authorized.Review,
            authorized.Current,
            ComplianceOperationsChangeReviewEventTypes
                .SupportCaseAssociated,
            reason:
                null,
            details:
                new
                {
                    previousSupportCaseReference,
                    previousSupportCaseUrl,
                    supportCaseReference,
                    supportCaseUrl,
                    cleared =
                        supportCaseReference is null &&
                        supportCaseUrl is null
                },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return Project(
            authorized.Review);
    }
    private async Task<AuthorizedReview>
        RequireReviewAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid changeReviewId,
            string permission,
            CancellationToken cancellationToken)
    {
        RequireCommandIdentity(
            targetOrganizationId,
            changeReviewId);

        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status401Unauthorized,
                    "change-review.security.context-required",
                    "An active security context is required.");
        }

        var target =
            new ComplianceOperationsTarget(
                ComplianceOperationsTarget.Organization,
                targetOrganizationId);

        if (
            !ComplianceOperationsTargetPolicy
                .CanOperate(
                    current,
                    target,
                    current.Permissions,
                    permission))
        {
            throw Forbidden(
                "change-review.security.target-denied",
                "The active security context is not authorized for this Change Review operation.");
        }

        var review =
            await db
                .Set<ComplianceChangeReview>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            changeReviewId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "change-review.not-found",
                    "The Change Review was not found.");

        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    current.Permissions,
                    permission,
                    review.CategoryKey))
        {
            throw Forbidden(
                "change-review.security.subject-denied",
                "The active security context is not authorized for the Change Review subject area.");
        }

        return new(
            current,
            review);
    }

    private static async Task
        RequireOpenRemediationAsync(
            TenantDbContext db,
            string linkedWorkKind,
            Guid linkedWorkId,
            CancellationToken cancellationToken)
    {
        if (
            string.Equals(
                linkedWorkKind,
                ComplianceOperationsLinkedWorkKinds.Task,
                StringComparison.Ordinal))
        {
            var item =
                await db
                    .Set<AssessmentWorkItem>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                linkedWorkId &&
                            !value.IsArchived,
                        cancellationToken);

            if (item is null)
            {
                throw Validation(
                    "change-review.linked-work.task-not-found",
                    "The linked Task was not found as an active remediation record.");
            }

            if (
                string.Equals(
                    item.Status,
                    WorkItemStatuses.Complete,
                    StringComparison.Ordinal) ||
                string.Equals(
                    item.Status,
                    WorkItemStatuses.Cancelled,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "change-review.linked-work.task-terminal",
                    "A declined Change Review must link to an open Task.");
            }

            return;
        }

        if (
            string.Equals(
                linkedWorkKind,
                ComplianceOperationsLinkedWorkKinds.Finding,
                StringComparison.Ordinal))
        {
            var finding =
                await db
                    .Set<AssessmentFinding>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                linkedWorkId &&
                            !value.IsArchived,
                        cancellationToken);

            if (finding is null)
            {
                throw Validation(
                    "change-review.linked-work.finding-not-found",
                    "The linked Finding was not found as an active remediation record.");
            }

            if (
                string.Equals(
                    finding.LifecycleState,
                    FindingLifecycleStates.Closed,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "change-review.linked-work.finding-terminal",
                    "A declined Change Review must link to a Finding that is not closed.");
            }

            return;
        }

        if (
            string.Equals(
                linkedWorkKind,
                ComplianceOperationsLinkedWorkKinds.Poam,
                StringComparison.Ordinal))
        {
            var poam =
                await LoadActivePoamItemAsync(
                    db,
                    linkedWorkId,
                    cancellationToken);

            if (poam is null)
            {
                throw Validation(
                    "change-review.linked-work.poam-not-found",
                    "The linked POA&M item was not found.");
            }

            if (
                string.Equals(
                    poam.Status,
                    PoamItemStates.Closed,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "change-review.linked-work.poam-terminal",
                    "A declined Change Review must link to an open POA&M item.");
            }

            return;
        }

        throw Validation(
            "change-review.linked-work.kind-invalid",
            "Linked remediation must be a Task, Finding, or POA&M item.");
    }

    private static async Task
        RequireClosedRemediationAsync(
            TenantDbContext db,
            string linkedWorkKind,
            Guid linkedWorkId,
            CancellationToken cancellationToken)
    {
        if (
            string.Equals(
                linkedWorkKind,
                ComplianceOperationsLinkedWorkKinds.Task,
                StringComparison.Ordinal))
        {
            var item =
                await db
                    .Set<AssessmentWorkItem>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                linkedWorkId &&
                            !value.IsArchived,
                        cancellationToken);

            if (
                item is null ||
                !string.Equals(
                    item.Status,
                    WorkItemStatuses.Complete,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "change-review.resolve.task-open",
                    "The linked Task must be completed before the Change Review can be resolved.");
            }

            return;
        }

        if (
            string.Equals(
                linkedWorkKind,
                ComplianceOperationsLinkedWorkKinds.Finding,
                StringComparison.Ordinal))
        {
            var finding =
                await db
                    .Set<AssessmentFinding>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                linkedWorkId &&
                            !value.IsArchived,
                        cancellationToken);

            if (
                finding is null ||
                !string.Equals(
                    finding.LifecycleState,
                    FindingLifecycleStates.Closed,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "change-review.resolve.finding-open",
                    "The linked Finding must be closed before the Change Review can be resolved.");
            }

            return;
        }

        if (
            string.Equals(
                linkedWorkKind,
                ComplianceOperationsLinkedWorkKinds.Poam,
                StringComparison.Ordinal))
        {
            var poam =
                await LoadActivePoamItemAsync(
                    db,
                    linkedWorkId,
                    cancellationToken);

            if (
                poam is null ||
                !string.Equals(
                    poam.Status,
                    PoamItemStates.Closed,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "change-review.resolve.poam-open",
                    "The linked POA&M item must be closed before the Change Review can be resolved.");
            }

            return;
        }

        throw Conflict(
            "change-review.resolve.linked-work-invalid",
            "The linked remediation type is not supported.");
    }

    // STEP240EDD2_ACTIVE_POAM_REMEDIATION
    private static async Task<AssessmentPoamItem?>
        LoadActivePoamItemAsync(
            TenantDbContext db,
            Guid poamItemId,
            CancellationToken cancellationToken)
    {
        return await (
                from item in
                    db.Set<AssessmentPoamItem>()
                        .AsNoTracking()
                join plan in
                    db.Set<AssessmentPoamPlan>()
                        .AsNoTracking()
                    on item.PlanId equals plan.Id
                where
                    item.Id == poamItemId &&
                    !item.IsArchived &&
                    !plan.IsArchived
                select item)
            .SingleOrDefaultAsync(
                cancellationToken);
    }
    private static void
        RequireRemediationViewPermission(
            ActiveSecurityContext current,
            string linkedWorkKind)
    {
        var permission =
            linkedWorkKind switch
            {
                ComplianceOperationsLinkedWorkKinds
                    .Task =>
                    ArtyPermissions.Work.View,

                ComplianceOperationsLinkedWorkKinds
                    .Finding =>
                    ArtyPermissions.Finding.View,

                ComplianceOperationsLinkedWorkKinds
                    .Poam =>
                    ArtyPermissions.Poam.View,

                _ =>
                    null
            };

        if (
            permission is null ||
            !current.Permissions.Contains(
                permission))
        {
            throw Forbidden(
                "change-review.linked-work.permission-denied",
                "The active security context cannot access the selected remediation domain.");
        }
    }

    private static string?
        NormalizeOptionalText(
            string? value,
            int maximumLength,
            string errorCode,
            string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw Validation(
                errorCode,
                $"{fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string?
        NormalizeSupportCaseUrl(
            string? value)
    {
        var normalized =
            NormalizeOptionalText(
                value,
                MaximumSupportCaseUrlLength,
                "change-review.support-case.url-too-long",
                "Support case URL");

        if (normalized is null)
        {
            return null;
        }

        if (
            !Uri.TryCreate(
                normalized,
                UriKind.Absolute,
                out var uri) ||
            (
                !string.Equals(
                    uri.Scheme,
                    Uri.UriSchemeHttps,
                    StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(
                    uri.Scheme,
                    Uri.UriSchemeHttp,
                    StringComparison.OrdinalIgnoreCase)
            ))
        {
            throw Validation(
                "change-review.support-case.url-invalid",
                "Support case URL must be an absolute HTTP or HTTPS URL.");
        }

        return normalized;
    }
    private static async Task<bool>
        MarkOwnNotificationReadAsync(
            TenantDbContext db,
            ComplianceChangeReview review,
            Guid recipientUserId,
            DateTime now,
            CancellationToken cancellationToken)
    {
        var notifications =
            await db
                .Set<TenantNotification>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            review.TargetOrganizationId &&
                        value.RecipientUserId ==
                            recipientUserId &&
                        value.SourceType ==
                            ComplianceOperationsChangeReviewNotificationContracts
                                .SourceType &&
                        value.SourceId ==
                            review.Id &&
                        !value.ReadAtUtc.HasValue &&
                        !value.DismissedAtUtc.HasValue &&
                        !value.WithdrawnAtUtc.HasValue)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var notification in notifications)
        {
            notification.ReadAtUtc =
                now;

            notification.UpdatedAtUtc =
                now;

            notification.ConcurrencyToken =
                Guid.NewGuid();
        }

        return notifications.Length > 0;
    }
    private static async Task
        WithdrawNotificationsAsync(
            TenantDbContext db,
            ComplianceChangeReview review,
            DateTime now,
            CancellationToken cancellationToken)
    {
        var notifications =
            await db
                .Set<TenantNotification>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            review.TargetOrganizationId &&
                        value.SourceType ==
                            ComplianceOperationsChangeReviewNotificationContracts
                                .SourceType &&
                        value.SourceId ==
                            review.Id &&
                        !value.WithdrawnAtUtc.HasValue)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var notification in notifications)
        {
            notification.WithdrawnAtUtc =
                now;

            notification.UpdatedAtUtc =
                now;

            notification.ConcurrencyToken =
                Guid.NewGuid();
        }
    }

    private static void AddEvent(
        TenantDbContext db,
        ComplianceChangeReview review,
        ActiveSecurityContext current,
        string eventType,
        string? reason,
        object details,
        DateTime now)
    {
        db.Set<ComplianceChangeReviewEvent>()
            .Add(
                new ComplianceChangeReviewEvent
                {
                    TargetOrganizationId =
                        review.TargetOrganizationId,

                    ChangeReviewId =
                        review.Id,

                    EventType =
                        eventType,

                    UserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    AccessPath =
                        current.AccessPath
                            .ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    Reason =
                        reason,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            details),

                    OccurredAtUtc =
                        now
                });
    }

    private static void RequirePending(
        ComplianceChangeReview review)
    {
        if (
            !string.Equals(
                review.Status,
                ComplianceOperationsChangeReviewStatuses
                    .Pending,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "change-review.decision.invalid-state",
                "Only a pending Change Review can receive an approval or decline decision.");
        }
    }

    private static void RequireConcurrency(
        ComplianceChangeReview review,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            review.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "change-review.concurrency.stale",
                "The Change Review changed since it was loaded. Reload before retrying.");
        }
    }

    private static void RequireCommandIdentity(
        Guid targetOrganizationId,
        Guid changeReviewId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "change-review.target.required",
                "A target Organization is required.");
        }

        if (changeReviewId == Guid.Empty)
        {
            throw Validation(
                "change-review.id.required",
                "A Change Review identifier is required.");
        }
    }

    private static string NormalizeLinkedWorkKind(
        string? value)
    {
        var normalized =
            value?.Trim();

        if (
            string.Equals(
                normalized,
                ComplianceOperationsLinkedWorkKinds.Task,
                StringComparison.OrdinalIgnoreCase))
        {
            return ComplianceOperationsLinkedWorkKinds
                .Task;
        }

        if (
            string.Equals(
                normalized,
                ComplianceOperationsLinkedWorkKinds.Finding,
                StringComparison.OrdinalIgnoreCase))
        {
            return ComplianceOperationsLinkedWorkKinds
                .Finding;
        }

        if (
            string.Equals(
                normalized,
                ComplianceOperationsLinkedWorkKinds.Poam,
                StringComparison.OrdinalIgnoreCase))
        {
            return ComplianceOperationsLinkedWorkKinds
                .Poam;
        }

        throw Validation(
            "change-review.linked-work.kind-invalid",
            "Linked remediation must be a Task, Finding, or POA&M item.");
    }

    private static string RequiredReason(
        string? value)
    {
        var reason =
            OptionalReason(
                value);

        return reason
            ??
            throw Validation(
                "change-review.reason.required",
                "A reason is required when declining a Change Review.");
    }

    private static string? OptionalReason(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
            MaximumReasonLength)
        {
            throw Validation(
                "change-review.reason.too-long",
                $"Change Review reason cannot exceed {MaximumReasonLength} characters.");
        }

        return normalized;
    }

    private static void Touch(
        ComplianceChangeReview review,
        DateTime now)
    {
        review.UpdatedAtUtc =
            now;

        review.ConcurrencyToken =
            Guid.NewGuid();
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
        catch (DbUpdateConcurrencyException exception)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status409Conflict,
                    "change-review.concurrency.conflict",
                    "The Change Review changed during the operation. Reload before retrying.",
                    exception);
        }
    }

    private static
        ComplianceChangeReviewLifecycleResult
        Project(
            ComplianceChangeReview review) =>
        new(
            review.Id,
            review.FriendlyNumber,
            review.Status,
            review.ConcurrencyToken,
            review.UpdatedAtUtc,
            review.ResolvedAtUtc,
            review.AssignedReviewerUserId,
            review.LinkedWorkKind,
            review.LinkedWorkId,
            review.SupportCaseReference,
            review.SupportCaseUrl);

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);

    private sealed record AuthorizedReview(
        ActiveSecurityContext Current,
        ComplianceChangeReview Review);
}