using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Arty.Application.OperatingCalendar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceScheduledReviewMaterializationResult(
    int Examined,
    int Materialized,
    int Existing,
    int ItemsCreated,
    int RecipientsCreated);

internal sealed record ScheduledReviewSnapshotSeed(
    Guid SubjectObjectId,
    string SubjectKind,
    int SourceVersion,
    Guid SourceConcurrencyToken,
    string SnapshotJson,
    string SnapshotFingerprint);

internal sealed record ScheduledReviewRoutingRecipient(
    string PrincipalKind,
    Guid PrincipalOrganizationId,
    Guid PrincipalId,
    string ResolutionSource);

internal sealed record ScheduledReviewRouting(
    Guid? PrimaryReviewerUserId,
    IReadOnlyList<ScheduledReviewRoutingRecipient> Recipients,
    IReadOnlyList<int> ReminderOffsetsDays,
    int? EscalateDaysPastDue);

internal sealed record ScheduledReviewOccurrenceResult(
    bool Examined,
    bool Materialized,
    bool Existing,
    int ItemsCreated,
    int RecipientsCreated)
{
    public static ScheduledReviewOccurrenceResult NoOp { get; } =
        new(
            false,
            false,
            false,
            0,
            0);
}

public static class
    ComplianceScheduledReviewMaterializationRetryRules
{
    public const int MaximumAttempts =
        3;

    public static bool IsRetryableSqlState(
        string? sqlState) =>
        sqlState is
            "40001" or
            "40P01" or
            "23505";

    public static bool IsRetryable(
        Exception exception)
    {
        ArgumentNullException.ThrowIfNull(
            exception);

        if (
            exception is PostgresException postgres &&
            IsRetryableSqlState(
                postgres.SqlState))
        {
            return true;
        }

        return
            exception.InnerException is not null &&
            IsRetryable(
                exception.InnerException);
    }
}

public sealed class
    ComplianceOperationsScheduledReviewMaterializationService
{
    private static readonly JsonSerializerOptions
        SnapshotJsonOptions =
        new()
        {
            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase
        };

    private readonly ComplianceOperationsRecipientAuthority?
        _recipientAuthority;
    private readonly Func<
        TenantDbContext,
        CancellationToken,
        Task<string>> _friendlyNumberAllocator;

    public ComplianceOperationsScheduledReviewMaterializationService(
        Func<
            TenantDbContext,
            CancellationToken,
            Task<string>>? friendlyNumberAllocator = null)
    {
        _friendlyNumberAllocator =
            friendlyNumberAllocator ??
            AllocateFriendlyNumberAsync;
    }

    /*
     * STEP240FEB_LIVE_RECIPIENT_AUTHORITY_CONSTRUCTOR
     *
     * Production materialization receives live recipient authority
     * explicitly. The original allocator-only constructor remains
     * available for deterministic low-level materialization tests,
     * where assignment intentionally fails closed.
     */
    public ComplianceOperationsScheduledReviewMaterializationService(
        ComplianceOperationsRecipientAuthority recipientAuthority,
        Func<
            TenantDbContext,
            CancellationToken,
            Task<string>>? friendlyNumberAllocator = null)
    {
        _recipientAuthority =
            recipientAuthority ??
            throw new ArgumentNullException(
                nameof(recipientAuthority));

        _friendlyNumberAllocator =
            friendlyNumberAllocator ??
            AllocateFriendlyNumberAsync;
    }

    public async Task<
        ComplianceScheduledReviewMaterializationResult>
        ProcessDueAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime nowUtc,
            int maximumOccurrences = 100,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Scheduled Review materialization time must be UTC.",
                nameof(nowUtc));
        }

        if (
            maximumOccurrences < 1 ||
            maximumOccurrences > 1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumOccurrences));
        }

        var examined =
            0;

        var materialized =
            0;

        var existing =
            0;

        var items =
            0;

        var recipients =
            0;

        while (
            examined <
            maximumOccurrences)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var cursorId =
                await db
                    .Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.NextOccurrenceAtUtc.HasValue &&
                            value.NextOccurrenceAtUtc.Value <=
                                nowUtc)
                    .OrderBy(
                        value =>
                            value.NextOccurrenceAtUtc)
                    .ThenBy(
                        value =>
                            value.ReviewScheduleId)
                    .Select(
                        value =>
                            (Guid?)value.Id)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (!cursorId.HasValue)
            {
                break;
            }

            var result =
                await MaterializeWithRetryAsync(
                    db,
                    targetOrganizationId,
                    cursorId.Value,
                    nowUtc,
                    cancellationToken);

            if (!result.Examined)
            {
                continue;
            }

            examined++;

            if (result.Materialized)
            {
                materialized++;
            }

            if (result.Existing)
            {
                existing++;
            }

            items +=
                result.ItemsCreated;

            recipients +=
                result.RecipientsCreated;
        }

        return new(
            examined,
            materialized,
            existing,
            items,
            recipients);
    }

    private async Task<
        ScheduledReviewOccurrenceResult>
        MaterializeWithRetryAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid cursorId,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        Exception? finalException =
            null;

        for (
            var attempt = 1;
            attempt <=
                ComplianceScheduledReviewMaterializationRetryRules
                    .MaximumAttempts;
            attempt++)
        {
            try
            {
                return await MaterializeOneAsync(
                    db,
                    targetOrganizationId,
                    cursorId,
                    nowUtc,
                    cancellationToken);
            }
            catch (Exception exception)
                when (
                    !cancellationToken
                        .IsCancellationRequested &&
                    ComplianceScheduledReviewMaterializationRetryRules
                        .IsRetryable(
                            exception))
            {
                finalException =
                    exception;

                db.ChangeTracker.Clear();

                if (
                    attempt <
                    ComplianceScheduledReviewMaterializationRetryRules
                        .MaximumAttempts)
                {
                    await Task.Delay(
                        TimeSpan.FromMilliseconds(
                            25 * attempt),
                        cancellationToken);
                }
            }
        }

        throw new InvalidOperationException(
            "Serializable Scheduled Review materialization did not converge after the allowed retry attempts.",
            finalException);
    }

    private async Task<
        ScheduledReviewOccurrenceResult>
        MaterializeOneAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid cursorId,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        IDbContextTransaction? transaction =
            null;

        if (db.Database.IsRelational())
        {
            transaction =
                await db.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken);
        }

        try
        {
            var cursor =
                await db
                    .Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                cursorId &&
                            value.TargetOrganizationId ==
                                targetOrganizationId,
                        cancellationToken);

            if (
                cursor is null ||
                !cursor.NextOccurrenceAtUtc.HasValue ||
                cursor.NextOccurrenceAtUtc.Value >
                    nowUtc)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(
                        cancellationToken);
                }

                return ScheduledReviewOccurrenceResult
                    .NoOp;
            }

            var schedule =
                await db
                    .Set<
                        ComplianceScheduledReviewScheduleVersion>()
                    .AsNoTracking()
                    .SingleAsync(
                        value =>
                            value.Id ==
                                cursor.CurrentScheduleVersionId &&
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ReviewScheduleId ==
                                cursor.ReviewScheduleId,
                        cancellationToken);

            if (!schedule.IsEnabled)
            {
                cursor.NextOccurrenceAtUtc =
                    null;

                TouchCursor(
                    cursor,
                    nowUtc);

                await db.SaveChangesAsync(
                    cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(
                        cancellationToken);
                }

                return new(
                    true,
                    false,
                    false,
                    0,
                    0);
            }

            if (
                !schedule.RecurrenceAnchorUtc.HasValue ||
                !schedule.DueAfterDays.HasValue)
            {
                throw new InvalidOperationException(
                    $"Scheduled Review schedule version '{schedule.Id}' predates the executable recurrence/due contract and cannot generate new review runs.");
            }

            var occurrence =
                cursor.NextOccurrenceAtUtc.Value;

            var occurrenceKey =
                BuildOccurrenceKey(
                    occurrence);

            var existingReview =
                await db
                    .Set<
                        ComplianceScheduledReview>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ReviewScheduleId ==
                                schedule.ReviewScheduleId &&
                            value.OccurrenceKey ==
                                occurrenceKey,
                        cancellationToken);

            if (existingReview is not null)
            {
                AdvanceCursor(
                    cursor,
                    schedule,
                    occurrence,
                    nowUtc);

                await db.SaveChangesAsync(
                    cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(
                        cancellationToken);
                }

                return new(
                    true,
                    false,
                    true,
                    0,
                    0);
            }

            ComplianceScheduledReviewTemplateVersion?
                templateVersion =
                null;

            /*
             * STEP240FEB_EXACT_MATERIALIZATION_TEMPLATE_PIN
             *
             * A referenced template must resolve through the exact
             * immutable TemplateVersionId frozen onto this schedule
             * version. A legacy schedule without that pin fails closed
             * rather than adopting a later template revision.
             */
            if (schedule.ReviewTemplateId.HasValue)
            {
                if (!schedule.TemplateVersionId.HasValue)
                {
                    throw new InvalidOperationException(
                        $"Scheduled Review schedule version '{schedule.Id}' references template '{schedule.ReviewTemplateId}' but does not pin an immutable template version.");
                }

                templateVersion =
                    await db
                        .Set<
                            ComplianceScheduledReviewTemplateVersion>()
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            value =>
                                value.Id ==
                                    schedule.TemplateVersionId.Value &&
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.ReviewTemplateId ==
                                    schedule.ReviewTemplateId.Value,
                            cancellationToken)
                    ??
                    throw new InvalidOperationException(
                        $"Scheduled Review schedule version '{schedule.Id}' references missing template version '{schedule.TemplateVersionId}'.");
            }
            else if (schedule.TemplateVersionId.HasValue)
            {
                throw new InvalidOperationException(
                    $"Scheduled Review schedule version '{schedule.Id}' pins template version '{schedule.TemplateVersionId}' without a template identifier.");
            }

            /*
             * STEP240FEB_EFFECTIVE_SCOPE_FILTER
             *
             * The immutable schedule ScopeKey and ScopeFilterJson
             * remain the exact effective-population boundary used
             * to freeze Scheduled Review subject snapshots.
             */
            var filter =
                ComplianceScheduledReviewScopeFilters
                    .Parse(
                        schedule.ScopeKey,
                        schedule.ScopeFilterJson);

            var snapshots =
                await ResolveSnapshotsAsync(
                    db,
                    targetOrganizationId,
                    schedule.ScopeKey,
                    filter,
                    nowUtc,
                    cancellationToken);

            var routing =
                await ResolveRoutingAsync(
                    db,
                    targetOrganizationId,
                    schedule.ResponsibilityArea,
                    templateVersion,
                    cancellationToken);

            /*
             * STEP240FEB_LIVE_ASSIGNMENT_AUTHORITY
             *
             * Configured responsibility principals are routing
             * provenance, not authorization grants. Assignment is
             * materialized only after current effective target and
             * Scheduled Review subject authority is revalidated.
             */
            var assignedReviewerUserId =
                await ResolveAssignedReviewerAsync(
                    routing,
                    targetOrganizationId,
                    schedule.ScopeKey,
                    cancellationToken);

            var friendlyNumber =
                await _friendlyNumberAllocator(
                    db,
                    cancellationToken);

            var review =
                new ComplianceScheduledReview
                {
                    Id =
                        Guid.NewGuid(),

                    TargetOrganizationId =
                        targetOrganizationId,

                    FriendlyNumber =
                        friendlyNumber,

                    ReviewScheduleId =
                        schedule.ReviewScheduleId,

                    ScheduleVersionId =
                        schedule.Id,

                    ReviewTemplateId =
                        schedule.ReviewTemplateId,

                    TemplateVersionId =
                        templateVersion?.Id,

                    OccurrenceKey =
                        occurrenceKey,

                    Title =
                        schedule.Name,

                    ScopeKey =
                        schedule.ScopeKey,

                    ResponsibilityArea =
                        schedule.ResponsibilityArea,

                    Status =
                        ComplianceOperationsScheduledReviewStatuses
                            .Pending,

                    AssignedReviewerUserId =
                        assignedReviewerUserId,

                    ScheduledForUtc =
                        occurrence,

                    DueAtUtc =
                        CalendarRecurrenceSchedule
                            .GetDueAtUtc(
                                occurrence,
                                schedule.TimeZoneId,
                                schedule.DueAfterDays.Value),

                    ReminderOffsetsDaysJson =
                        JsonSerializer.Serialize(
                            routing.ReminderOffsetsDays),

                    EscalateDaysPastDue =
                        routing.EscalateDaysPastDue,
                    GeneratedAtUtc =
                        nowUtc,

                    ConcurrencyToken =
                        Guid.NewGuid(),

                    CreatedAtUtc =
                        nowUtc,

                    UpdatedAtUtc =
                        nowUtc
                };

            db.Set<
                    ComplianceScheduledReview>()
                .Add(
                    review);

            foreach (
                var snapshot in snapshots)
            {
                db.Set<
                        ComplianceScheduledReviewItem>()
                    .Add(
                        new ComplianceScheduledReviewItem
                        {
                            Id =
                                Guid.NewGuid(),

                            TargetOrganizationId =
                                targetOrganizationId,

                            ScheduledReviewId =
                                review.Id,

                            ScopeKey =
                                schedule.ScopeKey,

                            SubjectKind =
                                snapshot.SubjectKind,

                            SubjectObjectId =
                                snapshot.SubjectObjectId,

                            SourceVersion =
                                snapshot.SourceVersion,

                            SourceConcurrencyToken =
                                snapshot.SourceConcurrencyToken,

                            SnapshotSchemaVersion =
                                1,

                            SnapshotFingerprint =
                                snapshot.SnapshotFingerprint,

                            SnapshotJson =
                                snapshot.SnapshotJson,

                            Disposition =
                                ComplianceOperationsScheduledReviewItemDispositions
                                    .Pending,

                            ConcurrencyToken =
                                Guid.NewGuid(),

                            CreatedAtUtc =
                                nowUtc,

                            UpdatedAtUtc =
                                nowUtc
                        });
            }

            foreach (
                var recipient in
                routing.Recipients)
            {
                db.Set<
                        ComplianceScheduledReviewRecipient>()
                    .Add(
                        new ComplianceScheduledReviewRecipient
                        {
                            Id =
                                Guid.NewGuid(),

                            TargetOrganizationId =
                                targetOrganizationId,

                            ScheduledReviewId =
                                review.Id,

                            PrincipalKind =
                                recipient.PrincipalKind,

                            PrincipalOrganizationId =
                                recipient.PrincipalOrganizationId,

                            PrincipalId =
                                recipient.PrincipalId,

                            ResolutionSource =
                                recipient.ResolutionSource,

                            CreatedAtUtc =
                                nowUtc
                        });
            }

            db.Set<
                    ComplianceScheduledReviewEvent>()
                .Add(
                    new ComplianceScheduledReviewEvent
                    {
                        Id =
                            Guid.NewGuid(),

                        TargetOrganizationId =
                            targetOrganizationId,

                        ScheduledReviewId =
                            review.Id,

                        EventType =
                            ComplianceOperationsScheduledReviewEventTypes
                                .Generated,

                        DetailsJson =
                            JsonSerializer.Serialize(
                                new
                                {
                                    occurrenceKey,
                                    scheduleVersionId =
                                        schedule.Id,
                                    templateVersionId =
                                        templateVersion?.Id,
                                    scopeKey =
                                        schedule.ScopeKey,
                                    scopeFilter =
                                        JsonSerializer.Deserialize<
                                            JsonElement>(
                                                schedule.ScopeFilterJson),
                                    populationCount =
                                        snapshots.Count
                                },
                                SnapshotJsonOptions),

                        OccurredAtUtc =
                            nowUtc
                    });

            AdvanceCursor(
                cursor,
                schedule,
                occurrence,
                nowUtc);

            await db.SaveChangesAsync(
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return new(
                true,
                true,
                false,
                snapshots.Count,
                routing.Recipients.Count);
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

    private static async Task<
        IReadOnlyList<ScheduledReviewSnapshotSeed>>
        ResolveSnapshotsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string scopeKey,
            ComplianceScheduledReviewScopeFilter filter,
            DateTime capturedAtUtc,
            CancellationToken cancellationToken)
    {
        return scopeKey switch
        {
            ComplianceScheduledReviewScopeKeys.Users =>
                await ResolveUsersAsync(
                    db,
                    targetOrganizationId,
                    filter,
                    capturedAtUtc,
                    cancellationToken),

            ComplianceScheduledReviewScopeKeys.Devices =>
                await ResolveDevicesAsync(
                    db,
                    targetOrganizationId,
                    filter,
                    capturedAtUtc,
                    cancellationToken),

            ComplianceScheduledReviewScopeKeys.Groups =>
                await ResolveGroupsAsync(
                    db,
                    targetOrganizationId,
                    filter,
                    capturedAtUtc,
                    cancellationToken),

            ComplianceScheduledReviewScopeKeys.PrivilegedAccess =>
                await ResolvePrivilegedAccessAsync(
                    db,
                    targetOrganizationId,
                    filter,
                    capturedAtUtc,
                    cancellationToken),

            ComplianceScheduledReviewScopeKeys.ServiceAccounts =>
                await ResolveServiceAccountsAsync(
                    db,
                    targetOrganizationId,
                    filter,
                    capturedAtUtc,
                    cancellationToken),

            ComplianceScheduledReviewScopeKeys.Software =>
                await ResolveSoftwareAsync(
                    db,
                    targetOrganizationId,
                    filter,
                    capturedAtUtc,
                    cancellationToken),

            _ =>
                throw new InvalidOperationException(
                    $"Unsupported Scheduled Review scope '{scopeKey}'.")
        };
    }

    private static async Task<
        IReadOnlyList<ScheduledReviewSnapshotSeed>>
        ResolveUsersAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceScheduledReviewScopeFilter filter,
            DateTime capturedAtUtc,
            CancellationToken cancellationToken)
    {
        var users =
            await db
                .Set<ComplianceUser>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted)
                .ToArrayAsync(
                    cancellationToken);

        var inactivity =
            await LoadSettingAsync<
                ComplianceInactivityRulesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .InactivityRules,
                    cancellationToken);

        IEnumerable<ComplianceUser> filtered =
            users;

        if (filter.UserTypes.Count > 0)
        {
            filtered =
                filtered.Where(
                    user =>
                        filter.UserTypes.Contains(
                            user.UserType,
                            StringComparer.OrdinalIgnoreCase));
        }

        if (filter.ClassificationKeys.Count > 0)
        {
            filtered =
                filtered.Where(
                    user =>
                        filter.ClassificationKeys.Contains(
                            user.ClassificationKey,
                            StringComparer.Ordinal));
        }

        if (filter.InactiveOnly)
        {
            if (!inactivity.UserInactiveDays.HasValue)
            {
                throw new InvalidOperationException(
                    "Scheduled Review inactive-user scope requires UserInactiveDays to be configured.");
            }

            var threshold =
                capturedAtUtc.AddDays(
                    -inactivity.UserInactiveDays.Value);

            filtered =
                filtered.Where(
                    user =>
                    {
                        var latest =
                            Latest(
                                user.LastSignInAtUtc,
                                user.LastNonInteractiveSignInAtUtc,
                                user.SourceCreatedAtUtc);

                        return
                            !latest.HasValue ||
                            latest.Value <=
                                threshold;
                    });
        }

        if (filter.ExcludedFromInactivityOnly)
        {
            var excluded =
                inactivity
                    .ExcludedCanonicalUserIds
                    .ToHashSet();

            filtered =
                filtered.Where(
                    user =>
                        excluded.Contains(
                            user.Id));
        }

        var selected =
            filtered
                .OrderBy(
                    user =>
                        user.DisplayName,
                    StringComparer.Ordinal)
                .ThenBy(
                    user =>
                        user.Id)
                .ToArray();

        var ids =
            selected
                .Select(
                    user =>
                        user.Id)
                .ToArray();

        var licenses =
            ids.Length == 0
                ? Array.Empty<ComplianceUserLicense>()
                : await db
                    .Set<ComplianceUserLicense>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            ids.Contains(
                                value.ComplianceUserId) &&
                            value.IsCurrent)
                    .OrderBy(
                        value =>
                            value.ComplianceUserId)
                    .ThenBy(
                        value =>
                            value.SourceLicenseId)
                    .ToArrayAsync(
                        cancellationToken);

        return selected
            .Select(
                user =>
                    Snapshot(
                        user.Id,
                        ComplianceScheduledReviewSubjectKinds
                            .User,
                        user.Version,
                        user.ConcurrencyToken,
                        new
                        {
                            capturedAtUtc,
                            user =
                                new
                                {
                                    user.Id,
                                    user.DisplayName,
                                    user.UserPrincipalName,
                                    user.Email,
                                    user.UserType,
                                    user.Status,
                                    user.ClassificationKey,
                                    user.Department,
                                    user.LastSignInAtUtc,
                                    user.LastNonInteractiveSignInAtUtc,
                                    user.SourceCreatedAtUtc,
                                    user.FirstObservedAtUtc,
                                    user.LastObservedAtUtc,
                                    user.Version
                                },
                            licenses =
                                licenses
                                    .Where(
                                        value =>
                                            value.ComplianceUserId ==
                                                user.Id)
                                    .Select(
                                        value =>
                                            new
                                            {
                                                value.SourceKey,
                                                value.SourceAuthorityKey,
                                                value.SourceLicenseId,
                                                value.SkuId,
                                                value.SkuPartNumber,
                                                value.DisplayName,
                                                value.State,
                                                value.LastObservedAtUtc
                                            })
                                    .ToArray()
                        }))
            .ToArray();
    }

    private static async Task<
        IReadOnlyList<ScheduledReviewSnapshotSeed>>
        ResolveDevicesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceScheduledReviewScopeFilter filter,
            DateTime capturedAtUtc,
            CancellationToken cancellationToken)
    {
        var devices =
            await db
                .Set<ComplianceDevice>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted)
                .ToArrayAsync(
                    cancellationToken);

        var inactivity =
            await LoadSettingAsync<
                ComplianceInactivityRulesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .InactivityRules,
                    cancellationToken);

        var coverage =
            await LoadSettingAsync<
                ComplianceDeviceCoverageRulesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .DeviceCoverageRules,
                    cancellationToken);

        IEnumerable<ComplianceDevice> filtered =
            devices;

        if (filter.ClassificationKeys.Count > 0)
        {
            filtered =
                filtered.Where(
                    device =>
                        filter.ClassificationKeys.Contains(
                            device.ClassificationKey,
                            StringComparer.Ordinal));
        }

        if (filter.OperatingSystems.Count > 0)
        {
            filtered =
                filtered.Where(
                    device =>
                        filter.OperatingSystems.Any(
                            requested =>
                                string.Equals(
                                    device.OperatingSystem,
                                    requested,
                                    StringComparison.OrdinalIgnoreCase) ||
                                (
                                    device.OperatingSystem is not null &&
                                    device.OperatingSystem.StartsWith(
                                        requested + " ",
                                        StringComparison.OrdinalIgnoreCase)
                                )));
        }

        if (filter.InactiveOnly)
        {
            if (!inactivity.DeviceInactiveDays.HasValue)
            {
                throw new InvalidOperationException(
                    "Scheduled Review inactive-device scope requires DeviceInactiveDays to be configured.");
            }

            var threshold =
                capturedAtUtc.AddDays(
                    -inactivity.DeviceInactiveDays.Value);

            filtered =
                filtered.Where(
                    device =>
                        device.LastObservedAtUtc <=
                            threshold);
        }

        var selectedBeforeCoverage =
            filtered.ToArray();

        var deviceIds =
            selectedBeforeCoverage
                .Select(
                    device =>
                        device.Id)
                .ToArray();

        var bindings =
            deviceIds.Length == 0
                ? Array.Empty<ComplianceSourceBinding>()
                : await db
                    .Set<ComplianceSourceBinding>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .Device &&
                            value.BindingState ==
                                ComplianceOperationsSourceBindingStates
                                    .Bound &&
                            value.CanonicalObjectId.HasValue &&
                            deviceIds.Contains(
                                value.CanonicalObjectId.Value))
                    .ToArrayAsync(
                        cancellationToken);

        var selected =
            selectedBeforeCoverage
                .Where(
                    device =>
                    {
                        if (!filter.MissingRequiredCoverageOnly)
                        {
                            return true;
                        }

                        if (
                            coverage.RequiredSourceKeys.Count ==
                            0)
                        {
                            return false;
                        }

                        var present =
                            bindings
                                .Where(
                                    binding =>
                                        binding.CanonicalObjectId ==
                                            device.Id)
                                .Select(
                                    binding =>
                                        binding.SourceKey)
                                .ToHashSet(
                                    StringComparer.Ordinal);

                        return coverage
                            .RequiredSourceKeys
                            .Any(
                                source =>
                                    !present.Contains(
                                        source));
                    })
                .OrderBy(
                    device =>
                        device.DisplayName,
                    StringComparer.Ordinal)
                .ThenBy(
                    device =>
                        device.Id)
                .ToArray();

        var selectedIds =
            selected
                .Select(
                    device =>
                        device.Id)
                .ToArray();

        var identifiers =
            selectedIds.Length == 0
                ? Array.Empty<ComplianceDeviceIdentifier>()
                : await db
                    .Set<ComplianceDeviceIdentifier>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            selectedIds.Contains(
                                value.ComplianceDeviceId) &&
                            value.IsCurrent)
                    .OrderBy(
                        value =>
                            value.ComplianceDeviceId)
                    .ThenBy(
                        value =>
                            value.IdentifierKind)
                    .ThenBy(
                        value =>
                            value.NormalizedValue)
                    .ToArrayAsync(
                        cancellationToken);

        return selected
            .Select(
                device =>
                    Snapshot(
                        device.Id,
                        ComplianceScheduledReviewSubjectKinds
                            .Device,
                        device.Version,
                        device.ConcurrencyToken,
                        new
                        {
                            capturedAtUtc,
                            device =
                                new
                                {
                                    device.Id,
                                    device.DisplayName,
                                    device.HostName,
                                    device.OperatingSystem,
                                    device.OperatingSystemVersion,
                                    device.Manufacturer,
                                    device.Model,
                                    device.SerialNumber,
                                    device.HardwareUuid,
                                    device.FirmwareVersion,
                                    device.ComplianceState,
                                    device.EncryptionState,
                                    device.ClassificationKey,
                                    device.FirstObservedAtUtc,
                                    device.LastObservedAtUtc,
                                    device.Version
                                },
                            identifiers =
                                identifiers
                                    .Where(
                                        value =>
                                            value.ComplianceDeviceId ==
                                                device.Id)
                                    .Select(
                                        value =>
                                            new
                                            {
                                                value.IdentifierKind,
                                                value.NormalizedValue,
                                                value.SourceKey,
                                                value.SourceAuthorityKey,
                                                value.SourceObjectId,
                                                value.StrengthRank,
                                                value.LastObservedAtUtc
                                            })
                                    .ToArray(),
                            sourceCoverage =
                                bindings
                                    .Where(
                                        value =>
                                            value.CanonicalObjectId ==
                                                device.Id)
                                    .Select(
                                        value =>
                                            value.SourceKey)
                                    .Distinct(
                                        StringComparer.Ordinal)
                                    .OrderBy(
                                        value =>
                                            value,
                                        StringComparer.Ordinal)
                                    .ToArray()
                        }))
            .ToArray();
    }

    private static async Task<
        IReadOnlyList<ScheduledReviewSnapshotSeed>>
        ResolveGroupsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceScheduledReviewScopeFilter filter,
            DateTime capturedAtUtc,
            CancellationToken cancellationToken)
    {
        var groups =
            await db
                .Set<ComplianceGroup>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted)
                .ToArrayAsync(
                    cancellationToken);

        IEnumerable<ComplianceGroup> filtered =
            groups;

        if (filter.GroupIds.Count > 0)
        {
            var requestedGroupIds =
                filter.GroupIds.ToHashSet();

            filtered =
                filtered.Where(
                    group =>
                        requestedGroupIds.Contains(
                            group.Id));
        }

        if (filter.PrivilegedOnly)
        {
            var privilegedGroupIds =
                (
                    await db
                        .Set<
                            CompliancePrivilegedAssignment>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.IsCurrent &&
                                value.ComplianceGroupId.HasValue)
                        .Select(
                            value =>
                                value.ComplianceGroupId!.Value)
                        .Distinct()
                        .ToArrayAsync(
                            cancellationToken)
                )
                .ToHashSet();

            filtered =
                filtered.Where(
                    group =>
                        group.IsRoleAssignable ||
                        privilegedGroupIds.Contains(
                            group.Id));
        }

        var selected =
            filtered
                .OrderBy(
                    group =>
                        group.DisplayName,
                    StringComparer.Ordinal)
                .ThenBy(
                    group =>
                        group.Id)
                .ToArray();

        var ids =
            selected
                .Select(
                    group =>
                        group.Id)
                .ToArray();

        var memberships =
            ids.Length == 0
                ? Array.Empty<ComplianceGroupMembership>()
                : await db
                    .Set<ComplianceGroupMembership>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            ids.Contains(
                                value.ComplianceGroupId) &&
                            value.IsCurrent)
                    .ToArrayAsync(
                        cancellationToken);

        var owners =
            ids.Length == 0
                ? Array.Empty<ComplianceGroupOwner>()
                : await db
                    .Set<ComplianceGroupOwner>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            ids.Contains(
                                value.ComplianceGroupId) &&
                            value.IsCurrent)
                    .ToArrayAsync(
                        cancellationToken);

        return selected
            .Select(
                group =>
                    Snapshot(
                        group.Id,
                        ComplianceScheduledReviewSubjectKinds
                            .Group,
                        group.Version,
                        group.ConcurrencyToken,
                        new
                        {
                            capturedAtUtc,
                            group =
                                new
                                {
                                    group.Id,
                                    group.DisplayName,
                                    group.GroupType,
                                    group.MembershipType,
                                    group.Email,
                                    group.IsRoleAssignable,
                                    group.IsSecurityEnabled,
                                    group.FirstObservedAtUtc,
                                    group.LastObservedAtUtc,
                                    group.Version
                                },
                            memberships =
                                memberships
                                    .Where(
                                        value =>
                                            value.ComplianceGroupId ==
                                                group.Id)
                                    .OrderBy(
                                        value =>
                                            value.MemberKind,
                                        StringComparer.Ordinal)
                                    .ThenBy(
                                        value =>
                                            value.MemberCanonicalId)
                                    .Select(
                                        value =>
                                            new
                                            {
                                                value.MemberKind,
                                                value.MemberCanonicalId,
                                                value.MembershipType,
                                                value.SourceKey,
                                                value.SourceAuthorityKey,
                                                value.AddedAtSourceUtc,
                                                value.LastObservedAtUtc
                                            })
                                    .ToArray(),
                            owners =
                                owners
                                    .Where(
                                        value =>
                                            value.ComplianceGroupId ==
                                                group.Id)
                                    .OrderBy(
                                        value =>
                                            value.ComplianceUserId)
                                    .Select(
                                        value =>
                                            new
                                            {
                                                value.ComplianceUserId,
                                                value.SourceKey,
                                                value.SourceAuthorityKey,
                                                value.LastObservedAtUtc
                                            })
                                    .ToArray()
                        }))
            .ToArray();
    }

    private static async Task<
        IReadOnlyList<ScheduledReviewSnapshotSeed>>
        ResolvePrivilegedAccessAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceScheduledReviewScopeFilter filter,
            DateTime capturedAtUtc,
            CancellationToken cancellationToken)
    {
        var assignments =
            await db
                .Set<
                    CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.IsCurrent)
                .ToArrayAsync(
                    cancellationToken);

        IEnumerable<
            CompliancePrivilegedAssignment> filtered =
            assignments;

        if (filter.AssignmentStates.Count > 0)
        {
            filtered =
                filtered.Where(
                    assignment =>
                        filter.AssignmentStates.Contains(
                            assignment.AssignmentState,
                            StringComparer.Ordinal));
        }

        if (filter.AssignmentPaths.Count > 0)
        {
            filtered =
                filtered.Where(
                    assignment =>
                        filter.AssignmentPaths.Contains(
                            assignment.AssignmentPath,
                            StringComparer.Ordinal));
        }

        var selected =
            filtered
                .OrderBy(
                    assignment =>
                        assignment.ComplianceUserId)
                .ThenBy(
                    assignment =>
                        assignment.RoleStableKey,
                    StringComparer.Ordinal)
                .ThenBy(
                    assignment =>
                        assignment.Id)
                .ToArray();

        var userIds =
            selected
                .Select(
                    assignment =>
                        assignment.ComplianceUserId)
                .Distinct()
                .ToArray();

        var groupIds =
            selected
                .Where(
                    assignment =>
                        assignment.ComplianceGroupId.HasValue)
                .Select(
                    assignment =>
                        assignment.ComplianceGroupId!.Value)
                .Distinct()
                .ToArray();

        var users =
            userIds.Length == 0
                ? Array.Empty<ComplianceUser>()
                : await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            userIds.Contains(
                                value.Id))
                    .ToArrayAsync(
                        cancellationToken);

        var groups =
            groupIds.Length == 0
                ? Array.Empty<ComplianceGroup>()
                : await db
                    .Set<ComplianceGroup>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            groupIds.Contains(
                                value.Id))
                    .ToArrayAsync(
                        cancellationToken);

        var userMap =
            users.ToDictionary(
                value =>
                    value.Id);

        var groupMap =
            groups.ToDictionary(
                value =>
                    value.Id);

        if (
            string.Equals(
                filter.PrivilegedSubjectLevel,
                "User",
                StringComparison.Ordinal))
        {
            return selected
                .GroupBy(
                    assignment =>
                        assignment.ComplianceUserId)
                .OrderBy(
                    group =>
                        group.Key)
                .Where(
                    group =>
                        userMap.TryGetValue(
                            group.Key,
                            out var user) &&
                        !user.IsDeleted)
                .Select(
                    group =>
                    {
                        var user =
                            userMap[group.Key];

                        var related =
                            group
                                .OrderBy(
                                    assignment =>
                                        assignment.RoleStableKey,
                                    StringComparer.Ordinal)
                                .ThenBy(
                                    assignment =>
                                        assignment.Id)
                                .ToArray();

                        return Snapshot(
                            user.Id,
                            ComplianceScheduledReviewSubjectKinds
                                .PrivilegedUser,
                            user.Version,
                            user.ConcurrencyToken,
                            new
                            {
                                capturedAtUtc,
                                user =
                                    new
                                    {
                                        user.Id,
                                        user.DisplayName,
                                        user.UserPrincipalName,
                                        user.Email,
                                        user.Status,
                                        user.ClassificationKey,
                                        user.Version
                                    },
                                assignments =
                                    related
                                        .Select(
                                            assignment =>
                                                AssignmentSnapshot(
                                                    assignment,
                                                    groupMap))
                                        .ToArray()
                            });
                    })
                .ToArray();
        }

        return selected
            .Select(
                assignment =>
                    Snapshot(
                        assignment.Id,
                        ComplianceScheduledReviewSubjectKinds
                            .PrivilegedAssignment,
                        assignment.Version,
                        assignment.ConcurrencyToken,
                        new
                        {
                            capturedAtUtc,
                            assignment =
                                AssignmentSnapshot(
                                    assignment,
                                    groupMap),
                            user =
                                userMap.TryGetValue(
                                    assignment.ComplianceUserId,
                                    out var user)
                                    ? new
                                    {
                                        user.Id,
                                        user.DisplayName,
                                        user.UserPrincipalName,
                                        user.Email,
                                        user.Status,
                                        user.ClassificationKey
                                    }
                                    : null
                        }))
            .ToArray();
    }

    private static object AssignmentSnapshot(
        CompliancePrivilegedAssignment assignment,
        IReadOnlyDictionary<Guid, ComplianceGroup> groups)
    {
        object? group =
            null;

        if (
            assignment.ComplianceGroupId.HasValue &&
            groups.TryGetValue(
                assignment.ComplianceGroupId.Value,
                out var value))
        {
            group =
                new
                {
                    value.Id,
                    value.DisplayName,
                    value.IsRoleAssignable,
                    value.IsSecurityEnabled
                };
        }

        return new
        {
            assignment.Id,
            assignment.ComplianceUserId,
            assignment.ComplianceGroupId,
            assignment.SourceKey,
            assignment.SourceAuthorityKey,
            assignment.SourceAssignmentId,
            assignment.RoleStableKey,
            assignment.RoleDisplayName,
            assignment.AssignmentState,
            assignment.AssignmentPath,
            assignment.ScopeType,
            assignment.ScopeObjectId,
            assignment.ScopeDisplayName,
            assignment.IsPimAssignment,
            assignment.AssignmentDateUtc,
            assignment.ExpirationUtc,
            assignment.FirstObservedAtUtc,
            assignment.LastObservedAtUtc,
            assignment.Version,
            group
        };
    }

    private static async Task<
        IReadOnlyList<ScheduledReviewSnapshotSeed>>
        ResolveServiceAccountsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceScheduledReviewScopeFilter filter,
            DateTime capturedAtUtc,
            CancellationToken cancellationToken)
    {
        var profiles =
            await db
                .Set<
                    ComplianceServiceAccountProfile>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var userIds =
            profiles
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .ToArray();

        var users =
            userIds.Length == 0
                ? Array.Empty<ComplianceUser>()
                : await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            userIds.Contains(
                                value.Id) &&
                            !value.IsDeleted)
                    .ToArrayAsync(
                        cancellationToken);

        var userMap =
            users.ToDictionary(
                value =>
                    value.Id);

        IEnumerable<
            ComplianceServiceAccountProfile> filtered =
            profiles.Where(
                profile =>
                    userMap.ContainsKey(
                        profile.ComplianceUserId));

        if (filter.DetectionStatuses.Count > 0)
        {
            filtered =
                filtered.Where(
                    profile =>
                        filter.DetectionStatuses.Contains(
                            profile.DetectionStatus,
                            StringComparer.Ordinal));
        }
        else
        {
            filtered =
                filtered.Where(
                    profile =>
                        profile.DetectionStatus !=
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Excluded);
        }

        if (filter.Subtypes.Count > 0)
        {
            filtered =
                filtered.Where(
                    profile =>
                        profile.Subtype is not null &&
                        filter.Subtypes.Contains(
                            profile.Subtype,
                            StringComparer.Ordinal));
        }

        return filtered
            .OrderBy(
                profile =>
                    userMap[
                        profile.ComplianceUserId]
                        .DisplayName,
                StringComparer.Ordinal)
            .ThenBy(
                profile =>
                    profile.ComplianceUserId)
            .Select(
                profile =>
                {
                    var user =
                        userMap[
                            profile.ComplianceUserId];

                    return Snapshot(
                        user.Id,
                        ComplianceScheduledReviewSubjectKinds
                            .ServiceAccount,
                        user.Version,
                        profile.ConcurrencyToken,
                        new
                        {
                            capturedAtUtc,
                            user =
                                new
                                {
                                    user.Id,
                                    user.DisplayName,
                                    user.UserPrincipalName,
                                    user.Email,
                                    user.UserType,
                                    user.Status,
                                    user.ClassificationKey,
                                    user.Department,
                                    user.LastSignInAtUtc,
                                    user.LastNonInteractiveSignInAtUtc,
                                    user.Version,
                                    user.ConcurrencyToken
                                },
                            profile =
                                new
                                {
                                    profile.Id,
                                    profile.DetectionStatus,
                                    profile.CandidateSignalsJson,
                                    profile.Subtype,
                                    profile.Purpose,
                                    profile.BusinessOwnerUserId,
                                    profile.TechnicalOwnerUserId,
                                    profile.AssociatedApplicationService,
                                    profile.InteractiveSignInAllowed,
                                    profile.ExpectedPrivilegeLevel,
                                    profile.ExpectedSystemsJson,
                                    profile.ExpirationOrReviewDateUtc,
                                    profile.ReviewCadence,
                                    profile.Notes,
                                    profile.ExceptionJustification,
                                    profile.ConfirmedAtUtc,
                                    profile.ConfirmedByUserId,
                                    profile.ExcludedAtUtc,
                                    profile.ExcludedByUserId,
                                    profile.LastReviewedAtUtc,
                                    profile.NextReviewAtUtc,
                                    profile.UpdatedAtUtc,
                                    profile.ConcurrencyToken
                                }
                        });
                })
            .ToArray();
    }

    private static async Task<
        IReadOnlyList<ScheduledReviewSnapshotSeed>>
        ResolveSoftwareAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceScheduledReviewScopeFilter filter,
            DateTime capturedAtUtc,
            CancellationToken cancellationToken)
    {
        var products =
            await db
                .Set<
                    ComplianceSoftwareProduct>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted)
                .ToArrayAsync(
                    cancellationToken);

        var productMap =
            products.ToDictionary(
                value =>
                    value.Id);

        if (
            string.Equals(
                filter.SoftwareLevel,
                "Version",
                StringComparison.Ordinal))
        {
            var versions =
                await db
                    .Set<
                        ComplianceSoftwareVersion>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            !value.IsDeleted)
                    .ToArrayAsync(
                        cancellationToken);

            IEnumerable<
                ComplianceSoftwareVersion> filteredVersions =
                versions.Where(
                    value =>
                        productMap.ContainsKey(
                            value.ComplianceSoftwareProductId));

            if (filter.GovernanceStatuses.Count > 0)
            {
                filteredVersions =
                    filteredVersions.Where(
                        version =>
                            filter.GovernanceStatuses.Contains(
                                version.GovernanceStatus,
                                StringComparer.Ordinal));
            }

            var selectedVersions =
                filteredVersions
                    .OrderBy(
                        version =>
                            productMap[
                                version.ComplianceSoftwareProductId]
                                .DisplayName,
                        StringComparer.Ordinal)
                    .ThenBy(
                        version =>
                            version.NormalizedVersion,
                        StringComparer.Ordinal)
                    .ThenBy(
                        version =>
                            version.Id)
                    .ToArray();

            var versionIds =
                selectedVersions
                    .Select(
                        version =>
                            version.Id)
                    .ToArray();

            var installations =
                versionIds.Length == 0
                    ? Array.Empty<
                        ComplianceSoftwareInstallation>()
                    : await db
                        .Set<
                            ComplianceSoftwareInstallation>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.IsCurrent &&
                                value.ComplianceSoftwareVersionId
                                    .HasValue &&
                                versionIds.Contains(
                                    value.ComplianceSoftwareVersionId
                                        .Value))
                        .ToArrayAsync(
                            cancellationToken);

            return selectedVersions
                .Select(
                    version =>
                    {
                        var product =
                            productMap[
                                version.ComplianceSoftwareProductId];

                        return Snapshot(
                            version.Id,
                            ComplianceScheduledReviewSubjectKinds
                                .SoftwareVersion,
                            version.Version,
                            version.ConcurrencyToken,
                            new
                            {
                                capturedAtUtc,
                                product =
                                    new
                                    {
                                        product.Id,
                                        product.DisplayName,
                                        product.Publisher,
                                        product.GovernanceStatus
                                    },
                                version =
                                    new
                                    {
                                        version.Id,
                                        version.NormalizedVersion,
                                        version.DisplayVersion,
                                        version.GovernanceStatus,
                                        version.GovernanceReason,
                                        version.FirstObservedAtUtc,
                                        version.LastObservedAtUtc,
                                        version.Version
                                    },
                                installations =
                                    installations
                                        .Where(
                                            value =>
                                                value.ComplianceSoftwareVersionId ==
                                                    version.Id)
                                        .OrderBy(
                                            value =>
                                                value.ComplianceDeviceId)
                                        .Select(
                                            InstallationSnapshot)
                                        .ToArray()
                            });
                    })
                .ToArray();
        }

        IEnumerable<
            ComplianceSoftwareProduct> filteredProducts =
            products;

        if (filter.GovernanceStatuses.Count > 0)
        {
            filteredProducts =
                filteredProducts.Where(
                    product =>
                        filter.GovernanceStatuses.Contains(
                            product.GovernanceStatus,
                            StringComparer.Ordinal));
        }

        var selectedProducts =
            filteredProducts
                .OrderBy(
                    product =>
                        product.DisplayName,
                    StringComparer.Ordinal)
                .ThenBy(
                    product =>
                        product.Id)
                .ToArray();

        var productIds =
            selectedProducts
                .Select(
                    product =>
                        product.Id)
                .ToArray();

        var relatedVersions =
            productIds.Length == 0
                ? Array.Empty<ComplianceSoftwareVersion>()
                : await db
                    .Set<
                        ComplianceSoftwareVersion>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            productIds.Contains(
                                value.ComplianceSoftwareProductId) &&
                            !value.IsDeleted)
                    .ToArrayAsync(
                        cancellationToken);

        var relatedInstallations =
            productIds.Length == 0
                ? Array.Empty<
                    ComplianceSoftwareInstallation>()
                : await db
                    .Set<
                        ComplianceSoftwareInstallation>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            productIds.Contains(
                                value.ComplianceSoftwareProductId) &&
                            value.IsCurrent)
                    .ToArrayAsync(
                        cancellationToken);

        return selectedProducts
            .Select(
                product =>
                    Snapshot(
                        product.Id,
                        ComplianceScheduledReviewSubjectKinds
                            .SoftwareProduct,
                        product.Version,
                        product.ConcurrencyToken,
                        new
                        {
                            capturedAtUtc,
                            product =
                                new
                                {
                                    product.Id,
                                    product.NormalizedKey,
                                    product.DisplayName,
                                    product.Publisher,
                                    product.GovernanceStatus,
                                    product.GovernanceReason,
                                    product.FirstObservedAtUtc,
                                    product.LastObservedAtUtc,
                                    product.Version
                                },
                            versions =
                                relatedVersions
                                    .Where(
                                        value =>
                                            value.ComplianceSoftwareProductId ==
                                                product.Id)
                                    .OrderBy(
                                        value =>
                                            value.NormalizedVersion,
                                        StringComparer.Ordinal)
                                    .Select(
                                        value =>
                                            new
                                            {
                                                value.Id,
                                                value.NormalizedVersion,
                                                value.DisplayVersion,
                                                value.GovernanceStatus,
                                                value.GovernanceReason,
                                                value.LastObservedAtUtc,
                                                value.Version
                                            })
                                    .ToArray(),
                            installations =
                                relatedInstallations
                                    .Where(
                                        value =>
                                            value.ComplianceSoftwareProductId ==
                                                product.Id)
                                    .OrderBy(
                                        value =>
                                            value.ComplianceDeviceId)
                                    .ThenBy(
                                        value =>
                                            value.Id)
                                    .Select(
                                        InstallationSnapshot)
                                    .ToArray()
                        }))
            .ToArray();
    }

    private static object InstallationSnapshot(
        ComplianceSoftwareInstallation installation) =>
        new
        {
            installation.Id,
            installation.ComplianceDeviceId,
            installation.ComplianceSoftwareProductId,
            installation.ComplianceSoftwareVersionId,
            installation.SourceKey,
            installation.SourceAuthorityKey,
            installation.SourceInstallationKey,
            installation.FirstObservedAtUtc,
            installation.LastObservedAtUtc
        };

    private static async Task<
        ScheduledReviewRouting>
        ResolveRoutingAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string responsibilityArea,
            ComplianceScheduledReviewTemplateVersion?
                templateVersion,
            CancellationToken cancellationToken)
    {
        var configuration =
            await LoadSettingAsync<
                ComplianceResponsibilitiesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .Responsibilities,
                    cancellationToken);

        var escalations =
            await LoadSettingAsync<
                ComplianceEscalationsConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .Escalations,
                    cancellationToken);

        var area =
            configuration.Areas
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.OperationalArea,
                            responsibilityArea,
                            StringComparison.Ordinal));

        var candidates =
            new List<
                ScheduledReviewRoutingRecipient>();

        if (area is not null)
        {
            if (area.PrimaryReviewer is not null)
            {
                candidates.Add(
                    ToRoutingRecipient(
                        area.PrimaryReviewer,
                        "PrimaryReviewer"));
            }

            if (area.BackupReviewer is not null)
            {
                candidates.Add(
                    ToRoutingRecipient(
                        area.BackupReviewer,
                        "BackupReviewer"));
            }

            foreach (
                var role in
                    area.ReviewerRoles)
            {
                candidates.Add(
                    ToRoutingRecipient(
                        role,
                        "ReviewerRole"));
            }

            if (area.EscalationManager is not null)
            {
                candidates.Add(
                    ToRoutingRecipient(
                        area.EscalationManager,
                        "EscalationManager"));
            }

            foreach (
                var role in
                    area.EscalationRoles)
            {
                candidates.Add(
                    ToRoutingRecipient(
                        role,
                        "EscalationRole"));
            }
        }

        foreach (
            var principal in
                escalations.Recipients)
        {
            candidates.Add(
                ToRoutingRecipient(
                    principal,
                    "GlobalEscalation"));
        }

        /*
         * The recipient table has one row per principal. If the same
         * principal is configured in multiple responsibility slots,
         * retain every source role in deterministic '+'-joined
         * provenance instead of silently discarding one.
         */
        var recipients =
            candidates
                .GroupBy(
                    value =>
                        new
                        {
                            value.PrincipalKind,
                            value.PrincipalOrganizationId,
                            value.PrincipalId
                        })
                .Select(
                    group =>
                    {
                        var first =
                            group.First();

                        return first with
                        {
                            ResolutionSource =
                                string.Join(
                                    "+",
                                    group
                                        .Select(
                                            value =>
                                                value.ResolutionSource)
                                        .Distinct(
                                            StringComparer.Ordinal)
                                        .OrderBy(
                                            value =>
                                                value,
                                            StringComparer.Ordinal))
                        };
                    })
                .ToArray();

        var primary =
            area?.PrimaryReviewer is not null &&
            area.PrimaryReviewer.Kind ==
                ComplianceSettingsPrincipalKinds.User
                ? area.PrimaryReviewer.Id
                : (Guid?)null;

        var reminderOffsets =
            (
                templateVersion is null
                    ? Array.Empty<int>()
                    : ComplianceScheduledReviewNotificationRules
                        .ParseReminderOffsetsDays(
                            templateVersion
                                .ReminderOffsetsDaysJson)
            )
            .Concat(
                escalations.ReminderDaysBeforeDue)
            .Where(
                value =>
                    value >= 0)
            .Distinct()
            .OrderBy(
                value =>
                    value)
            .ToArray();

        return new(
            primary,
            recipients,
            reminderOffsets,
            escalations.EscalateDaysPastDue);
    }

    private async Task<Guid?>
        ResolveAssignedReviewerAsync(
            ScheduledReviewRouting routing,
            Guid targetOrganizationId,
            string scopeKey,
            CancellationToken cancellationToken)
    {
        if (_recipientAuthority is null)
        {
            /*
             * The compatibility constructor is retained for low-level
             * deterministic materialization tests. Production worker
             * construction always provides live recipient authority.
             * Without authority, assignment fails closed.
             */
            return null;
        }

        foreach (
            var source in
                new[]
                {
                    "PrimaryReviewer",
                    "BackupReviewer"
                })
        {
            var candidate =
                routing.Recipients
                    .FirstOrDefault(
                        value =>
                            string.Equals(
                                value.PrincipalKind,
                                ComplianceSettingsPrincipalKinds.User,
                                StringComparison.Ordinal) &&
                            HasResolutionSource(
                                value.ResolutionSource,
                                source));

            if (candidate is null)
            {
                continue;
            }

            var principal =
                new ComplianceSettingsPrincipalReference
                {
                    Kind =
                        candidate.PrincipalKind,
                    OrganizationId =
                        candidate
                            .PrincipalOrganizationId,
                    Id =
                        candidate.PrincipalId
                };

            if (
                await _recipientAuthority
                    .IsEligibleExplicitUserAsync(
                        principal,
                        targetOrganizationId,
                        scopeKey,
                        cancellationToken))
            {
                return candidate.PrincipalId;
            }
        }

        return null;
    }

    internal static bool HasResolutionSource(
        string value,
        string source) =>
        value
            .Split(
                '+',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .Contains(
                source,
                StringComparer.Ordinal);
    private static ScheduledReviewRoutingRecipient
        ToRoutingRecipient(
            ComplianceSettingsPrincipalReference principal,
            string source) =>
        new(
            principal.Kind,
            principal.OrganizationId,
            principal.Id,
            source);

    private static async Task<T>
        LoadSettingAsync<T>(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sectionKey,
            CancellationToken cancellationToken)
        where T : class
    {
        var section =
            await db
                .Set<
                    ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            sectionKey,
                    cancellationToken);

        var json =
            section?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    sectionKey);

        var element =
            JsonSerializer.Deserialize<
                JsonElement>(
                    json);

        var normalized =
            ComplianceOperationsSettingsSchema
                .Normalize(
                    sectionKey,
                    element);

        return JsonSerializer.Deserialize<T>(
                normalized.ConfigurationJson,
                ComplianceOperationsSettingsDefaults
                    .JsonOptions)
            ??
            throw new InvalidOperationException(
                $"Compliance Operations setting '{sectionKey}' could not be deserialized.");
    }

    private static ScheduledReviewSnapshotSeed Snapshot(
        Guid subjectObjectId,
        string subjectKind,
        int sourceVersion,
        Guid sourceConcurrencyToken,
        object value)
    {
        var json =
            JsonSerializer.Serialize(
                value,
                SnapshotJsonOptions);

        var hash =
            Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(
                            json)))
                .ToLowerInvariant();

        return new(
            subjectObjectId,
            subjectKind,
            sourceVersion,
            sourceConcurrencyToken,
            json,
            hash);
    }

    private static string BuildOccurrenceKey(
        DateTime occurrenceUtc)
    {
        if (
            occurrenceUtc.Kind !=
            DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Scheduled Review occurrence must be UTC.",
                nameof(occurrenceUtc));
        }

        return occurrenceUtc.ToString(
            "yyyyMMdd'T'HHmmssfffffff'Z'",
            CultureInfo.InvariantCulture);
    }

    private static void AdvanceCursor(
        ComplianceScheduledReviewScheduleCursor cursor,
        ComplianceScheduledReviewScheduleVersion schedule,
        DateTime occurrence,
        DateTime nowUtc)
    {
        cursor.LastMaterializedOccurrenceAtUtc =
            occurrence;

        cursor.NextOccurrenceAtUtc =
            CalendarRecurrenceSchedule
                .GetNextOccurrence(
                    schedule.RecurrenceAnchorUtc!.Value,
                    schedule.TimeZoneId,
                    schedule.RecurrenceRule,
                    occurrence);

        TouchCursor(
            cursor,
            nowUtc);
    }

    private static void TouchCursor(
        ComplianceScheduledReviewScheduleCursor cursor,
        DateTime nowUtc)
    {
        cursor.LastEvaluatedAtUtc =
            nowUtc;

        cursor.UpdatedAtUtc =
            nowUtc;

        cursor.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static DateTime? Latest(
        params DateTime?[] values)
    {
        DateTime? latest =
            null;

        foreach (
            var value in values)
        {
            if (
                value.HasValue &&
                (
                    !latest.HasValue ||
                    value.Value >
                    latest.Value
                ))
            {
                latest =
                    value;
            }
        }

        return latest;
    }

    private static Task<string>
        AllocateFriendlyNumberAsync(
            TenantDbContext db,
            CancellationToken cancellationToken) =>
        TargetFriendlyNumberAllocator
            .AllocateAsync(
                db,
                TargetFriendlyNumberPrefixes
                    .ScheduledReview,
                cancellationToken);
}
