using System.Security.Cryptography;
using System.Text;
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
    DispositionComplianceScheduledReviewItemCommand(
        Guid TargetOrganizationId,
        Guid ScheduledReviewId,
        Guid ScheduledReviewItemId,
        Guid ExpectedReviewConcurrencyToken,
        Guid ExpectedItemConcurrencyToken,
        string Disposition,
        string? Reason,
        string? LinkedWorkKind = null,
        Guid? LinkedWorkId = null);

public sealed record
    BulkApproveComplianceScheduledReviewItemCommand(
        Guid ScheduledReviewItemId,
        Guid ExpectedItemConcurrencyToken,
        string? Reason = null);

public sealed record
    BulkApproveComplianceScheduledReviewItemsCommand(
        Guid TargetOrganizationId,
        Guid ScheduledReviewId,
        Guid ExpectedReviewConcurrencyToken,
        IReadOnlyList<
            BulkApproveComplianceScheduledReviewItemCommand>
            Items);

public sealed record
    AttestComplianceScheduledReviewCommand(
        Guid TargetOrganizationId,
        Guid ScheduledReviewId,
        Guid ExpectedReviewConcurrencyToken,
        string Statement);

public sealed record
    ComplianceScheduledReviewItemDispositionResult(
        Guid ScheduledReviewId,
        Guid ScheduledReviewItemId,
        string ReviewStatus,
        string Disposition,
        string? DispositionReason,
        string? LinkedWorkKind,
        Guid? LinkedWorkId,
        Guid ReviewConcurrencyToken,
        Guid ItemConcurrencyToken,
        DateTime UpdatedAtUtc);

public sealed record
    BulkApproveComplianceScheduledReviewItemResult(
        Guid ScheduledReviewItemId,
        bool Succeeded,
        ComplianceScheduledReviewItemDispositionResult?
            Item,
        int? ErrorStatusCode,
        string? ErrorCode,
        string? Error);

public sealed record
    BulkApproveComplianceScheduledReviewItemsResult(
        int RequestedCount,
        int SucceededCount,
        int FailedCount,
        Guid ReviewConcurrencyToken,
        IReadOnlyList<
            BulkApproveComplianceScheduledReviewItemResult>
            Items);

public sealed record
    ComplianceScheduledReviewAttestationResult(
        Guid ScheduledReviewId,
        string FriendlyNumber,
        string Status,
        int PendingCount,
        int ApprovedCount,
        int ExceptionCount,
        int SnapshotSchemaVersion,
        string SnapshotFingerprint,
        DateTime AttestedAtUtc,
        Guid ConcurrencyToken);

public sealed class
    ComplianceOperationsScheduledReviewLifecycleException
    : Exception
{
    public ComplianceOperationsScheduledReviewLifecycleException(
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

    public ComplianceOperationsScheduledReviewLifecycleException(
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
    ComplianceOperationsScheduledReviewLifecycleService
{
    private const int MaximumReasonLength =
        4000;

    private const int MaximumAttestationStatementLength =
        4000;

    private const int MaximumBulkApprovalItems =
        100;

    private const int AttestationSnapshotSchemaVersion =
        1;

    private static readonly JsonSerializerOptions
        SnapshotJsonOptions =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,
                WriteIndented =
                    false
            };

    private readonly ICurrentSecurityContext
        _securityContext;

    public ComplianceOperationsScheduledReviewLifecycleService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    // STEP240FDB_ITEM_DISPOSITION
    public async Task<
        ComplianceScheduledReviewItemDispositionResult>
        DispositionAsync(
            TenantDbContext db,
            DispositionComplianceScheduledReviewItemCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireCommandIdentity(
            command.TargetOrganizationId,
            command.ScheduledReviewId);

        if (command.ScheduledReviewItemId == Guid.Empty)
        {
            throw Validation(
                "scheduled-review.item.id.required",
                "A Scheduled Review item identifier is required.");
        }

        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ScheduledReviewId,
                P.ScheduledReviews.Execute,
                cancellationToken);

        RequireMutableReview(
            authorized.Review);

        RequireReviewConcurrency(
            authorized.Review,
            command.ExpectedReviewConcurrencyToken);

        var item =
            await db
                .Set<ComplianceScheduledReviewItem>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.ScheduledReviewItemId &&
                        value.ScheduledReviewId ==
                            authorized.Review.Id &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "scheduled-review.item.not-found",
                    "The Scheduled Review item was not found.");

        if (
            !string.Equals(
                item.ScopeKey,
                authorized.Review.ScopeKey,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduled-review.item.scope-mismatch",
                "The Scheduled Review item scope does not match its review.");
        }

        if (
            !string.Equals(
                item.Disposition,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Pending,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduled-review.item.already-dispositioned",
                "The Scheduled Review item already has a terminal disposition.");
        }

        RequireItemConcurrency(
            item,
            command.ExpectedItemConcurrencyToken);

        var disposition =
            NormalizeDisposition(
                command.Disposition);

        string? reason;
        string? linkedWorkKind =
            null;
        Guid? linkedWorkId =
            null;

        if (
            string.Equals(
                disposition,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Approved,
                StringComparison.Ordinal))
        {
            reason =
                OptionalReason(
                    command.Reason);

            if (
                !string.IsNullOrWhiteSpace(
                    command.LinkedWorkKind) ||
                (
                    command.LinkedWorkId.HasValue &&
                    command.LinkedWorkId.Value !=
                        Guid.Empty
                ))
            {
                throw Validation(
                    "scheduled-review.item.approval-remediation-not-allowed",
                    "An Approved certification item cannot carry Exception remediation.");
            }
        }
        else
        {
            reason =
                RequiredReason(
                    command.Reason);

            (
                linkedWorkKind,
                linkedWorkId
            ) =
                await NormalizeOptionalRemediationAsync(
                    db,
                    authorized.Current,
                    command.LinkedWorkKind,
                    command.LinkedWorkId,
                    cancellationToken);
        }

        var now =
            DateTime.UtcNow;

        item.Disposition =
            disposition;

        item.DispositionReason =
            reason;

        item.DispositionDetailsJson =
            JsonSerializer.Serialize(
                new
                {
                    linkedWorkKind,
                    linkedWorkId
                },
                SnapshotJsonOptions);

        item.LinkedWorkKind =
            linkedWorkKind;

        item.LinkedWorkId =
            linkedWorkId;

        item.DispositionByUserId =
            authorized.Current.UserId;

        item.ActorOrganizationId =
            authorized.Current.ActorOrganizationId;

        item.AccessPath =
            authorized.Current.AccessPath
                .ToString();

        item.Designation =
            authorized.Current.Designation?
                .ToString();

        item.AccessGrantId =
            authorized.Current.AccessGrantId;

        item.DispositionAtUtc =
            now;

        TouchItem(
            item,
            now);

        if (
            string.Equals(
                authorized.Review.Status,
                ComplianceOperationsScheduledReviewStatuses
                    .Pending,
                StringComparison.Ordinal))
        {
            authorized.Review.Status =
                ComplianceOperationsScheduledReviewStatuses
                    .InProgress;

            authorized.Review.StartedAtUtc ??=
                now;
        }

        TouchReview(
            authorized.Review,
            now);

        AddEvent(
            db,
            authorized.Review,
            item,
            authorized.Current,
            ComplianceOperationsScheduledReviewEventTypes
                .ItemDispositioned,
            reason,
            new
            {
                disposition,
                linkedWorkKind,
                linkedWorkId
            },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return ProjectItem(
            authorized.Review,
            item);
    }

    // STEP240FDB_BULK_APPROVAL
    public async Task<
        BulkApproveComplianceScheduledReviewItemsResult>
        BulkApproveAsync(
            TenantDbContext db,
            BulkApproveComplianceScheduledReviewItemsCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireCommandIdentity(
            command.TargetOrganizationId,
            command.ScheduledReviewId);

        if (
            command.Items is null ||
            command.Items.Count == 0)
        {
            throw Validation(
                "scheduled-review.bulk.items-required",
                "Bulk approval requires at least one Scheduled Review item.");
        }

        if (
            command.Items.Count >
            MaximumBulkApprovalItems)
        {
            throw Validation(
                "scheduled-review.bulk.too-many-items",
                $"Bulk approval cannot exceed {MaximumBulkApprovalItems} items per request.");
        }

        var duplicateItemId =
            command.Items
                .GroupBy(
                    item =>
                        item.ScheduledReviewItemId)
                .FirstOrDefault(
                    group =>
                        group.Count() > 1)?
                .Key;

        if (duplicateItemId.HasValue)
        {
            throw Validation(
                "scheduled-review.bulk.duplicate-item",
                $"Scheduled Review item '{duplicateItemId.Value:D}' appears more than once in the bulk request.");
        }

        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ScheduledReviewId,
                P.ScheduledReviews.BulkApprove,
                cancellationToken);

        RequireMutableReview(
            authorized.Review);

        RequireReviewConcurrency(
            authorized.Review,
            command.ExpectedReviewConcurrencyToken);

        var currentReviewToken =
            authorized.Review.ConcurrencyToken;

        db.ChangeTracker.Clear();

        var results =
            new List<
                BulkApproveComplianceScheduledReviewItemResult>(
                    command.Items.Count);

        var succeeded =
            0;

        foreach (var item in command.Items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var result =
                    await DispositionAsync(
                        db,
                        new
                            DispositionComplianceScheduledReviewItemCommand(
                                command.TargetOrganizationId,
                                command.ScheduledReviewId,
                                item.ScheduledReviewItemId,
                                currentReviewToken,
                                item.ExpectedItemConcurrencyToken,
                                ComplianceOperationsScheduledReviewItemDispositions
                                    .Approved,
                                item.Reason),
                        cancellationToken);

                currentReviewToken =
                    result.ReviewConcurrencyToken;

                results.Add(
                    new
                        BulkApproveComplianceScheduledReviewItemResult(
                            item.ScheduledReviewItemId,
                            Succeeded:
                                true,
                            Item:
                                result,
                            ErrorStatusCode:
                                null,
                            ErrorCode:
                                null,
                            Error:
                                null));

                succeeded++;
            }
            catch (
                ComplianceOperationsScheduledReviewLifecycleException
                    exception)
            {
                results.Add(
                    new
                        BulkApproveComplianceScheduledReviewItemResult(
                            item.ScheduledReviewItemId,
                            Succeeded:
                                false,
                            Item:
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
                 * Each item remains an independent persistence
                 * decision. A stale/invalid item cannot leak tracked
                 * mutation into the next item in the batch.
                 */
                db.ChangeTracker.Clear();
            }
        }

        if (succeeded > 0)
        {
            var reviewAfterItems =
                await RequireReviewAsync(
                    db,
                    command.TargetOrganizationId,
                    command.ScheduledReviewId,
                    P.ScheduledReviews.BulkApprove,
                    cancellationToken);

            RequireReviewConcurrency(
                reviewAfterItems.Review,
                currentReviewToken);

            var now =
                DateTime.UtcNow;

            AddEvent(
                db,
                reviewAfterItems.Review,
                item:
                    null,
                reviewAfterItems.Current,
                ComplianceOperationsScheduledReviewEventTypes
                    .BulkDispositioned,
                reason:
                    null,
                details:
                    new
                    {
                        requestedCount =
                            command.Items.Count,
                        succeededCount =
                            succeeded,
                        failedCount =
                            command.Items.Count -
                            succeeded
                    },
                now);

            TouchReview(
                reviewAfterItems.Review,
                now);

            await SaveAsync(
                db,
                cancellationToken);

            currentReviewToken =
                reviewAfterItems.Review
                    .ConcurrencyToken;
        }

        return new(
            RequestedCount:
                command.Items.Count,
            SucceededCount:
                succeeded,
            FailedCount:
                command.Items.Count -
                succeeded,
            ReviewConcurrencyToken:
                currentReviewToken,
            Items:
                results.AsReadOnly());
    }

    // STEP240FDB_ATTESTATION
    public async Task<
        ComplianceScheduledReviewAttestationResult>
        AttestAsync(
            TenantDbContext db,
            AttestComplianceScheduledReviewCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireCommandIdentity(
            command.TargetOrganizationId,
            command.ScheduledReviewId);

        var statement =
            RequiredAttestationStatement(
                command.Statement);

        var authorized =
            await RequireReviewAsync(
                db,
                command.TargetOrganizationId,
                command.ScheduledReviewId,
                P.ScheduledReviews.Attest,
                cancellationToken);

        RequireMutableReview(
            authorized.Review);

        RequireReviewConcurrency(
            authorized.Review,
            command.ExpectedReviewConcurrencyToken);

        var items =
            await db
                .Set<ComplianceScheduledReviewItem>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ScheduledReviewId ==
                            command.ScheduledReviewId)
                .OrderBy(
                    value =>
                        value.SubjectKind)
                .ThenBy(
                    value =>
                        value.SubjectObjectId)
                .ToArrayAsync(
                    cancellationToken);

        var pendingCount =
            items.Count(
                item =>
                    string.Equals(
                        item.Disposition,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Pending,
                        StringComparison.Ordinal));

        if (pendingCount > 0)
        {
            throw Conflict(
                "scheduled-review.attestation.pending-items",
                "Every Scheduled Review item must be dispositioned before attestation.");
        }

        var invalidDisposition =
            items.FirstOrDefault(
                item =>
                    !ComplianceOperationsScheduledReviewItemDispositions
                        .IsTerminal(
                            item.Disposition));

        if (invalidDisposition is not null)
        {
            throw Conflict(
                "scheduled-review.attestation.invalid-disposition",
                "The Scheduled Review contains an item with a non-terminal disposition.");
        }

        var schedule =
            await db
                .Set<ComplianceScheduledReviewScheduleVersion>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            authorized.Review.ScheduleVersionId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken)
            ??
            throw Conflict(
                "scheduled-review.attestation.schedule-version-missing",
                "The immutable Scheduled Review schedule version could not be resolved.");

        ComplianceScheduledReviewTemplateVersion?
            template =
                null;

        if (
            authorized.Review.TemplateVersionId
                .HasValue)
        {
            template =
                await db
                    .Set<ComplianceScheduledReviewTemplateVersion>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                authorized.Review
                                    .TemplateVersionId
                                    .Value &&
                            value.TargetOrganizationId ==
                                command.TargetOrganizationId,
                        cancellationToken);

            if (template is null)
            {
                throw Conflict(
                    "scheduled-review.attestation.template-version-missing",
                    "The immutable Scheduled Review template version could not be resolved.");
            }
        }

        var recipients =
            await db
                .Set<ComplianceScheduledReviewRecipient>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ScheduledReviewId ==
                            command.ScheduledReviewId)
                .OrderBy(
                    value =>
                        value.PrincipalKind)
                .ThenBy(
                    value =>
                        value.PrincipalOrganizationId)
                .ThenBy(
                    value =>
                        value.PrincipalId)
                .ToArrayAsync(
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var snapshotJson =
            JsonSerializer.Serialize(
                new
                {
                    schemaVersion =
                        AttestationSnapshotSchemaVersion,

                    review =
                        new
                        {
                            authorized.Review.Id,
                            authorized.Review.FriendlyNumber,
                            authorized.Review.ReviewScheduleId,
                            authorized.Review.ScheduleVersionId,
                            authorized.Review.ReviewTemplateId,
                            authorized.Review.TemplateVersionId,
                            authorized.Review.OccurrenceKey,
                            authorized.Review.Title,
                            authorized.Review.ScopeKey,
                            authorized.Review.ResponsibilityArea,
                            authorized.Review.ScheduledForUtc,
                            authorized.Review.DueAtUtc,
                            reminderOffsets =
                                ParseRequiredJson(
                                    authorized.Review
                                        .ReminderOffsetsDaysJson,
                                    "scheduled-review.attestation.reminder-plan-invalid"),

                            authorized.Review
                                .EscalateDaysPastDue,
                            authorized.Review.GeneratedAtUtc,
                            authorized.Review.StartedAtUtc
                        },

                    scheduleVersion =
                        new
                        {
                            schedule.Id,
                            schedule.ReviewScheduleId,
                            schedule.VersionNumber,
                            schedule.DefinitionFingerprint,
                            schedule.Name,
                            schedule.ScopeKey,
                            schedule.ResponsibilityArea,
                            schedule.RecurrenceRule,
                            schedule.RecurrenceAnchorUtc,
                            schedule.TimeZoneId,
                            schedule.DueAfterDays,
                            scopeFilter =
                                ParseRequiredJson(
                                    schedule.ScopeFilterJson,
                                    "scheduled-review.attestation.schedule-scope-filter-invalid"),
                            definition =
                                ParseRequiredJson(
                                    schedule.DefinitionJson,
                                    "scheduled-review.attestation.schedule-definition-invalid")
                        },

                    templateVersion =
                        template is null
                            ? null
                            : new
                            {
                                template.Id,
                                template.ReviewTemplateId,
                                template.VersionNumber,
                                template.DefinitionFingerprint,
                                template.Name,
                                template.ScopeKey,
                                template.ResponsibilityArea,
                                template.RecurrenceRule,
                                template.RecurrenceAnchorUtc,
                                template.TimeZoneId,
                                template.DueAfterDays,
                                scopeFilter =
                                    ParseRequiredJson(
                                        template.ScopeFilterJson,
                                        "scheduled-review.attestation.template-scope-filter-invalid"),
                                reminderOffsets =
                                    ParseRequiredJson(
                                        template.ReminderOffsetsDaysJson,
                                        "scheduled-review.attestation.template-reminders-invalid"),
                                definition =
                                    ParseRequiredJson(
                                        template.DefinitionJson,
                                        "scheduled-review.attestation.template-definition-invalid")
                            },

                    routing =
                        recipients.Select(
                            recipient =>
                                new
                                {
                                    recipient.PrincipalKind,
                                    recipient.PrincipalOrganizationId,
                                    recipient.PrincipalId,
                                    recipient.ResolutionSource
                                }),

                    items =
                        items.Select(
                            item =>
                                new
                                {
                                    item.Id,
                                    item.ScopeKey,
                                    item.SubjectKind,
                                    item.SubjectObjectId,
                                    item.SourceVersion,
                                    item.SourceConcurrencyToken,
                                    item.SnapshotSchemaVersion,
                                    item.SnapshotFingerprint,
                                    sourceSnapshot =
                                        ParseRequiredJson(
                                            item.SnapshotJson,
                                            "scheduled-review.attestation.item-snapshot-invalid"),
                                    item.Disposition,
                                    item.DispositionReason,
                                    dispositionDetails =
                                        ParseOptionalJson(
                                            item.DispositionDetailsJson,
                                            "scheduled-review.attestation.item-disposition-details-invalid"),
                                    item.LinkedWorkKind,
                                    item.LinkedWorkId,
                                    item.DispositionByUserId,
                                    item.ActorOrganizationId,
                                    item.AccessPath,
                                    item.Designation,
                                    item.AccessGrantId,
                                    item.DispositionAtUtc
                                }),

                    summary =
                        new
                        {
                            totalCount =
                                items.Length,
                            approvedCount =
                                items.Count(
                                    item =>
                                        string.Equals(
                                            item.Disposition,
                                            ComplianceOperationsScheduledReviewItemDispositions
                                                .Approved,
                                            StringComparison.Ordinal)),
                            exceptionCount =
                                items.Count(
                                    item =>
                                        string.Equals(
                                            item.Disposition,
                                            ComplianceOperationsScheduledReviewItemDispositions
                                                .Exception,
                                            StringComparison.Ordinal))
                        },

                    attestation =
                        new
                        {
                            statement,
                            userId =
                                authorized.Current.UserId,
                            actorOrganizationId =
                                authorized.Current.ActorOrganizationId,
                            accessPath =
                                authorized.Current.AccessPath
                                    .ToString(),
                            designation =
                                authorized.Current.Designation?
                                    .ToString(),
                            accessGrantId =
                                authorized.Current.AccessGrantId,
                            attestedAtUtc =
                                now
                        }
                },
                SnapshotJsonOptions);

        var snapshotFingerprint =
            ComputeSha256(
                snapshotJson);

        authorized.Review.Status =
            ComplianceOperationsScheduledReviewStatuses
                .Completed;

        authorized.Review.StartedAtUtc ??=
            now;

        authorized.Review.CompletedAtUtc =
            now;

        authorized.Review.AttestedByUserId =
            authorized.Current.UserId;

        authorized.Review.AttestedActorOrganizationId =
            authorized.Current.ActorOrganizationId;

        authorized.Review.AttestedAccessPath =
            authorized.Current.AccessPath
                .ToString();

        authorized.Review.AttestedDesignation =
            authorized.Current.Designation?
                .ToString();

        authorized.Review.AttestedAccessGrantId =
            authorized.Current.AccessGrantId;

        authorized.Review.AttestedAtUtc =
            now;

        authorized.Review.AttestationSnapshotSchemaVersion =
            AttestationSnapshotSchemaVersion;

        authorized.Review.AttestationSnapshotFingerprint =
            snapshotFingerprint;

        authorized.Review.AttestationJson =
            snapshotJson;

        TouchReview(
            authorized.Review,
            now);

        var approvedCount =
            items.Count(
                item =>
                    string.Equals(
                        item.Disposition,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Approved,
                        StringComparison.Ordinal));

        var exceptionCount =
            items.Count(
                item =>
                    string.Equals(
                        item.Disposition,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Exception,
                        StringComparison.Ordinal));

        // STEP240FEB_NOTIFICATION_WITHDRAWAL
        await WithdrawNotificationsAsync(
            db,
            authorized.Review,
            now,
            cancellationToken);
        AddEvent(
            db,
            authorized.Review,
            item:
                null,
            authorized.Current,
            ComplianceOperationsScheduledReviewEventTypes
                .Attested,
            statement,
            new
            {
                snapshotSchemaVersion =
                    AttestationSnapshotSchemaVersion,
                snapshotFingerprint,
                itemCount =
                    items.Length,
                approvedCount,
                exceptionCount
            },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return new(
            authorized.Review.Id,
            authorized.Review.FriendlyNumber,
            authorized.Review.Status,
            PendingCount:
                0,
            ApprovedCount:
                approvedCount,
            ExceptionCount:
                exceptionCount,
            SnapshotSchemaVersion:
                AttestationSnapshotSchemaVersion,
            SnapshotFingerprint:
                snapshotFingerprint,
            AttestedAtUtc:
                now,
            ConcurrencyToken:
                authorized.Review.ConcurrencyToken);
    }

    private async Task<AuthorizedReview>
        RequireReviewAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid scheduledReviewId,
            string permission,
            CancellationToken cancellationToken)
    {
        RequireCommandIdentity(
            targetOrganizationId,
            scheduledReviewId);

        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status401Unauthorized,
                    "scheduled-review.security.context-required",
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
                "scheduled-review.security.target-denied",
                "The active security context is not authorized for this Scheduled Review operation.");
        }

        var review =
            await db
                .Set<ComplianceScheduledReview>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            scheduledReviewId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "scheduled-review.not-found",
                    "The Scheduled Review was not found.");

        /*
         * Execute, BulkApprove, and Attest all require the canonical
         * subject-specific *.Certify permission in addition to the
         * Scheduled Review action permission.
         */
        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    current.Permissions,
                    permission,
                    review.ScopeKey))
        {
            throw Forbidden(
                "scheduled-review.security.subject-denied",
                "The active security context is not authorized to certify the Scheduled Review subject area.");
        }

        return new(
            current,
            review);
    }

    private static async Task<
        (string? Kind, Guid? Id)>
        NormalizeOptionalRemediationAsync(
            TenantDbContext db,
            ActiveSecurityContext current,
            string? linkedWorkKind,
            Guid? linkedWorkId,
            CancellationToken cancellationToken)
    {
        var hasKind =
            !string.IsNullOrWhiteSpace(
                linkedWorkKind);

        var hasId =
            linkedWorkId.HasValue &&
            linkedWorkId.Value !=
                Guid.Empty;

        if (!hasKind && !hasId)
        {
            return (
                null,
                null);
        }

        if (!hasKind || !hasId)
        {
            throw Validation(
                "scheduled-review.exception.remediation-pair-required",
                "Exception remediation requires both a remediation type and identifier.");
        }

        var normalizedKind =
            NormalizeLinkedWorkKind(
                linkedWorkKind);

        RequireRemediationViewPermission(
            current,
            normalizedKind);

        await RequireOpenRemediationAsync(
            db,
            normalizedKind,
            linkedWorkId!.Value,
            cancellationToken);

        return (
            normalizedKind,
            linkedWorkId.Value);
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
                    "scheduled-review.exception.task-not-found",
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
                    "scheduled-review.exception.task-terminal",
                    "Exception remediation must link to an open Task.");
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
                    "scheduled-review.exception.finding-not-found",
                    "The linked Finding was not found as an active remediation record.");
            }

            if (
                string.Equals(
                    finding.LifecycleState,
                    FindingLifecycleStates.Closed,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "scheduled-review.exception.finding-terminal",
                    "Exception remediation must link to a Finding that is not closed.");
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
                await (
                        from item in
                            db.Set<AssessmentPoamItem>()
                                .AsNoTracking()
                        join plan in
                            db.Set<AssessmentPoamPlan>()
                                .AsNoTracking()
                            on item.PlanId equals plan.Id
                        where
                            item.Id ==
                                linkedWorkId &&
                            !item.IsArchived &&
                            !plan.IsArchived
                        select item
                    )
                    .SingleOrDefaultAsync(
                        cancellationToken);

            if (poam is null)
            {
                throw Validation(
                    "scheduled-review.exception.poam-not-found",
                    "The linked POA&M item was not found.");
            }

            if (
                string.Equals(
                    poam.Status,
                    PoamItemStates.Closed,
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "scheduled-review.exception.poam-terminal",
                    "Exception remediation must link to an open POA&M item.");
            }

            return;
        }

        throw Validation(
            "scheduled-review.exception.remediation-kind-invalid",
            "Exception remediation must be a Task, Finding, or POA&M item.");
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
                "scheduled-review.exception.remediation-permission-denied",
                "The active security context cannot access the selected remediation domain.");
        }
    }

    private static void RequireMutableReview(
        ComplianceScheduledReview review)
    {
        if (
            string.Equals(
                review.Status,
                ComplianceOperationsScheduledReviewStatuses
                    .Completed,
                StringComparison.Ordinal) ||
            string.Equals(
                review.Status,
                ComplianceOperationsScheduledReviewStatuses
                    .Cancelled,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduled-review.lifecycle.terminal",
                "A completed or cancelled Scheduled Review is immutable.");
        }

        if (
            !string.Equals(
                review.Status,
                ComplianceOperationsScheduledReviewStatuses
                    .Pending,
                StringComparison.Ordinal) &&
            !string.Equals(
                review.Status,
                ComplianceOperationsScheduledReviewStatuses
                    .InProgress,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduled-review.lifecycle.invalid-state",
                "The Scheduled Review is not in an executable state.");
        }
    }

    private static void RequireReviewConcurrency(
        ComplianceScheduledReview review,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            review.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "scheduled-review.concurrency.stale",
                "The Scheduled Review changed since it was loaded. Reload before retrying.");
        }
    }

    private static void RequireItemConcurrency(
        ComplianceScheduledReviewItem item,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            item.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "scheduled-review.item.concurrency.stale",
                "The Scheduled Review item changed since it was loaded. Reload before retrying.");
        }
    }

    private static string NormalizeDisposition(
        string? value)
    {
        var normalized =
            value?.Trim();

        if (
            string.Equals(
                normalized,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Approved,
                StringComparison.OrdinalIgnoreCase))
        {
            return ComplianceOperationsScheduledReviewItemDispositions
                .Approved;
        }

        if (
            string.Equals(
                normalized,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Exception,
                StringComparison.OrdinalIgnoreCase))
        {
            return ComplianceOperationsScheduledReviewItemDispositions
                .Exception;
        }

        throw Validation(
            "scheduled-review.item.disposition-invalid",
            "Scheduled Review item disposition must be Approved or Exception.");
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
            "scheduled-review.exception.remediation-kind-invalid",
            "Exception remediation must be a Task, Finding, or POA&M item.");
    }

    private static string RequiredReason(
        string? value)
    {
        return OptionalReason(
            value)
            ??
            throw Validation(
                "scheduled-review.exception.reason-required",
                "An Exception disposition requires a reason.");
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
                "scheduled-review.item.reason-too-long",
                $"Scheduled Review item reason cannot exceed {MaximumReasonLength} characters.");
        }

        return normalized;
    }

    private static string
        RequiredAttestationStatement(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                "scheduled-review.attestation.statement-required",
                "An explicit attestation statement is required.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
            MaximumAttestationStatementLength)
        {
            throw Validation(
                "scheduled-review.attestation.statement-too-long",
                $"Attestation statement cannot exceed {MaximumAttestationStatementLength} characters.");
        }

        return normalized;
    }

    private static void RequireCommandIdentity(
        Guid targetOrganizationId,
        Guid scheduledReviewId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "scheduled-review.target.required",
                "A target Organization is required.");
        }

        if (scheduledReviewId == Guid.Empty)
        {
            throw Validation(
                "scheduled-review.id.required",
                "A Scheduled Review identifier is required.");
        }
    }

    private static void TouchReview(
        ComplianceScheduledReview review,
        DateTime now)
    {
        review.UpdatedAtUtc =
            now;

        review.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void TouchItem(
        ComplianceScheduledReviewItem item,
        DateTime now)
    {
        item.UpdatedAtUtc =
            now;

        item.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static async Task
        WithdrawNotificationsAsync(
            TenantDbContext db,
            ComplianceScheduledReview review,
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
                            ComplianceOperationsScheduledReviewNotificationContracts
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
        ComplianceScheduledReview review,
        ComplianceScheduledReviewItem? item,
        ActiveSecurityContext current,
        string eventType,
        string? reason,
        object details,
        DateTime now)
    {
        db.Set<ComplianceScheduledReviewEvent>()
            .Add(
                new ComplianceScheduledReviewEvent
                {
                    TargetOrganizationId =
                        review.TargetOrganizationId,

                    ScheduledReviewId =
                        review.Id,

                    ScheduledReviewItemId =
                        item?.Id,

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
                            details,
                            SnapshotJsonOptions),

                    OccurredAtUtc =
                        now
                });
    }

    private static JsonElement ParseRequiredJson(
        string value,
        string errorCode)
    {
        try
        {
            return JsonSerializer.Deserialize<
                JsonElement>(
                    value);
        }
        catch (JsonException exception)
        {
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status409Conflict,
                    errorCode,
                    "Immutable Scheduled Review snapshot data is not valid JSON.",
                    exception);
        }
    }

    private static JsonElement? ParseOptionalJson(
        string? value,
        string errorCode)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return ParseRequiredJson(
            value,
            errorCode);
    }

    private static string ComputeSha256(
        string value)
    {
        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        value)))
            .ToLowerInvariant();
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
        catch (
            DbUpdateConcurrencyException
                exception)
        {
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status409Conflict,
                    "scheduled-review.concurrency.conflict",
                    "The Scheduled Review changed during the operation. Reload before retrying.",
                    exception);
        }
        catch (
            DbUpdateException
                exception)
        {
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status409Conflict,
                    "scheduled-review.persistence.conflict",
                    "The Scheduled Review operation conflicted with persisted governance state.",
                    exception);
        }
    }

    private static
        ComplianceScheduledReviewItemDispositionResult
        ProjectItem(
            ComplianceScheduledReview review,
            ComplianceScheduledReviewItem item) =>
        new(
            review.Id,
            item.Id,
            review.Status,
            item.Disposition,
            item.DispositionReason,
            item.LinkedWorkKind,
            item.LinkedWorkId,
            review.ConcurrencyToken,
            item.ConcurrencyToken,
            item.UpdatedAtUtc);

    private static
        ComplianceOperationsScheduledReviewLifecycleException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        ComplianceOperationsScheduledReviewLifecycleException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static
        ComplianceOperationsScheduledReviewLifecycleException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);

    private sealed record AuthorizedReview(
        ActiveSecurityContext Current,
        ComplianceScheduledReview Review);
}