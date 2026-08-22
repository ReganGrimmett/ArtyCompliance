using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.OperatingCalendar;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Data.Tenant.OperatingCalendar;

public sealed class CalendarSchedulingTenantException
    : Exception
{
    public CalendarSchedulingTenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class AssessmentSchedulingTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public AssessmentSchedulingTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<CalendarSchedulingSettingsResult>
        GetSettingsAsync(
            TenantDbContext db,
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId: null,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Calendar.View);

        var settings =
            await GetSettingsEntityAsync(
                db,
                organizationId,
                tracking: false,
                cancellationToken);

        if (settings is null)
        {
            return DefaultSettings(
                organizationId);
        }

        ValidatePersistedSettings(
            settings);

        return ToSettingsResult(
            settings);
    }

    public async Task<CalendarSchedulingSettingsResult>
        UpdateSettingsAsync(
            TenantDbContext db,
            Guid organizationId,
            UpdateCalendarSchedulingSettingsRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId: null,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Calendar.Manage);

        if (current.AssessmentId.HasValue)
        {
            throw Forbidden(
                "scheduling.context.organization_scope_required",
                "Organization scheduling settings require an Organization-scoped security context.");
        }

        Rule(
            () =>
                CalendarSchedulingRules
                    .ValidateDailyCapacity(
                        request.MaximumAssessmentsPerDay));

        var normalizedTimeZoneId =
            Rule(
                () =>
                    CalendarSchedulingRules
                        .NormalizeTimeZoneId(
                            request.TimeZoneId));

        var settings =
            await GetSettingsEntityAsync(
                db,
                organizationId,
                tracking: true,
                cancellationToken);

        var now =
            DateTime.UtcNow;

        if (settings is null)
        {
            if (request.ExpectedConcurrencyToken.HasValue)
            {
                throw Conflict(
                    "scheduling.settings.concurrency",
                    "Scheduling settings were created after this workspace was loaded.");
            }

            settings =
                new CalendarSchedulingSettings
                {
                    TargetOrganizationId =
                        organizationId,

                    MaximumAssessmentsPerDay =
                        request.MaximumAssessmentsPerDay,

                    TimeZoneId =
                        normalizedTimeZoneId,

                    BlockResourceConflicts =
                        request.BlockResourceConflicts,

                    CreatedByUserId =
                        current.UserId,

                    CreatedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            db.Set<CalendarSchedulingSettings>()
                .Add(settings);

            AddAudit(
                db,
                settings.Id,
                "SchedulingSettings",
                assessmentId: null,
                calendarItemId: null,
                current,
                organizationId,
                "SettingsCreated",
                new
                {
                    settings.MaximumAssessmentsPerDay,
                    settings.TimeZoneId,
                    settings.BlockResourceConflicts
                },
                now);
        }
        else
        {
            RequireConcurrency(
                settings.ConcurrencyToken,
                request.ExpectedConcurrencyToken,
                "Scheduling settings");

            settings.MaximumAssessmentsPerDay =
                request.MaximumAssessmentsPerDay;

            settings.TimeZoneId =
                normalizedTimeZoneId;

            settings.BlockResourceConflicts =
                request.BlockResourceConflicts;

            settings.UpdatedByUserId =
                current.UserId;

            settings.UpdatedAtUtc =
                now;

            settings.ConcurrencyToken =
                Guid.NewGuid();

            AddAudit(
                db,
                settings.Id,
                "SchedulingSettings",
                assessmentId: null,
                calendarItemId: null,
                current,
                organizationId,
                "SettingsUpdated",
                new
                {
                    settings.MaximumAssessmentsPerDay,
                    settings.TimeZoneId,
                    settings.BlockResourceConflicts
                },
                now);
        }

        await SaveAsync(
            db,
            cancellationToken);

        return ToSettingsResult(
            settings);
    }

    public async Task<AssessmentScheduleResult?>
        GetScheduleAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Calendar.View);

        await RequireAssessmentExistsAsync(
            db,
            assessmentId,
            cancellationToken);

        var item =
            await FindCanonicalScheduleAsync(
                db,
                assessmentId,
                tracking: false,
                cancellationToken);

        return item is null
            ? null
            : await ToScheduleResultAsync(
                db,
                assessmentId,
                item,
                cancellationToken);
    }

    public async Task<AssessmentSchedulePreviewResult>
        PreviewAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            PreviewAssessmentScheduleRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Calendar.View);

        await RequireAssessmentExistsAsync(
            db,
            assessmentId,
            cancellationToken);

        Rule(
            () =>
                CalendarSchedulingRules
                    .ValidateUtcInterval(
                        request.StartAtUtc,
                        request.EndAtUtc));

        var currentItem =
            await FindCanonicalScheduleAsync(
                db,
                assessmentId,
                tracking: false,
                cancellationToken);

        return await PreviewCoreAsync(
            db,
            organizationId,
            assessmentId,
            currentItem?.Id,
            request.StartAtUtc,
            request.EndAtUtc,
            cancellationToken);
    }

    public async Task<AssessmentScheduleResult>
        SetScheduleAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            SetAssessmentScheduleRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Calendar.Manage);

        Rule(
            () =>
                CalendarSchedulingRules
                    .ValidateUtcInterval(
                        request.StartAtUtc,
                        request.EndAtUtc));

        var normalizedItemTimeZoneId =
            Rule(
                () =>
                    CalendarSchedulingRules
                        .NormalizeTimeZoneId(
                            request.TimeZoneId));

        if (
            request.AllowConflictOverride &&
            string.IsNullOrWhiteSpace(
                request.OverrideReason))
        {
            throw Validation(
                "scheduling.override.reason_required",
                "A scheduling conflict override requires a reason.");
        }

        var assessment =
            await db.Assessments
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "scheduling.assessment.not_found",
                    "Assessment was not found.");

        RequireMutableAssessment(
            assessment);

        RequireAssessmentConcurrency(
            assessment,
            request.ExpectedAssessmentConcurrencyToken);

        var item =
            await FindCanonicalScheduleAsync(
                db,
                assessmentId,
                tracking: true,
                cancellationToken);

        if (item is null)
        {
            if (
                request
                    .ExpectedCalendarConcurrencyToken
                    .HasValue)
            {
                throw Conflict(
                    "scheduling.calendar.concurrency",
                    "The Assessment schedule changed after it was loaded.");
            }
        }
        else
        {
            RequireConcurrency(
                item.ConcurrencyToken,
                request.ExpectedCalendarConcurrencyToken,
                "Assessment schedule");

            if (item.IsArchived)
            {
                throw Conflict(
                    "scheduling.calendar.archived",
                    "An archived canonical Assessment schedule requires explicit reconciliation.");
            }

            if (
                string.Equals(
                    item.Status,
                    CalendarItemStatuses.Completed,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "scheduling.calendar.completed",
                    "A completed Assessment schedule cannot be silently rescheduled.");
            }

            if (
                string.Equals(
                    item.Status,
                    CalendarItemStatuses.Scheduled,
                    StringComparison.Ordinal) &&
                item.StartAtUtc == request.StartAtUtc &&
                item.DueAtUtc == request.EndAtUtc &&
                item.IsAllDay == request.IsAllDay &&
                string.Equals(
                    item.TimeZoneId,
                    normalizedItemTimeZoneId,
                    StringComparison.Ordinal) &&
                assessment.AssessmentDate ==
                    request.StartAtUtc)
            {
                return await ToScheduleResultAsync(
                    db,
                    assessmentId,
                    item,
                    cancellationToken);
            }
        }

        var preview =
            await PreviewCoreAsync(
                db,
                organizationId,
                assessmentId,
                item?.Id,
                request.StartAtUtc,
                request.EndAtUtc,
                cancellationToken);

        if (
            preview.HasBlockingConflicts &&
            !request.AllowConflictOverride)
        {
            throw Conflict(
                "scheduling.conflict.detected",
                "The requested Assessment schedule conflicts with configured capacity or assigned resource availability.");
        }

        var now =
            DateTime.UtcNow;

        var action =
            item is null
                ? "AssessmentScheduleCreated"
                : "AssessmentScheduleUpdated";

        if (item is null)
        {
            item =
                new ComplianceCalendarItem
                {
                    AssessmentId =
                        assessment.Id,

                    Title =
                        string.IsNullOrWhiteSpace(
                            assessment.Name)
                            ? "Assessment"
                            : assessment.Name.Trim(),

                    Description =
                        "Canonical Assessment schedule.",

                    KindKey =
                        CalendarSchedulingRules
                            .AssessmentKind,

                    Status =
                        CalendarItemStatuses.Scheduled,

                    PriorityKey =
                        CalendarPriorityKeys.Normal,

                    SourceType =
                        CalendarSourceTypes.Assessment,

                    SourceId =
                        assessment.Id,

                    SourceVersionId =
                        null,

                    SourceStableKey =
                        CalendarSchedulingRules
                            .AssessmentStableKey(
                                assessment.Id),

                    StartAtUtc =
                        request.StartAtUtc,

                    DueAtUtc =
                        request.EndAtUtc,

                    IsAllDay =
                        request.IsAllDay,

                    TimeZoneId =
                        normalizedItemTimeZoneId,

                    CreatedByUserId =
                        current.UserId,

                    CreatedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            db.Set<ComplianceCalendarItem>()
                .Add(item);
        }
        else
        {
            item.Title =
                string.IsNullOrWhiteSpace(
                    assessment.Name)
                    ? "Assessment"
                    : assessment.Name.Trim();

            item.Description =
                "Canonical Assessment schedule.";

            item.KindKey =
                CalendarSchedulingRules
                    .AssessmentKind;

            item.StartAtUtc =
                request.StartAtUtc;

            item.DueAtUtc =
                request.EndAtUtc;

            item.IsAllDay =
                request.IsAllDay;

            item.TimeZoneId =
                normalizedItemTimeZoneId;

            item.Status =
                CalendarItemStatuses.Scheduled;

            item.CancelledAtUtc =
                null;

            item.CancelledByUserId =
                null;

            item.CompletedAtUtc =
                null;

            item.CompletedByUserId =
                null;

            item.UpdatedByUserId =
                current.UserId;

            item.UpdatedAtUtc =
                now;

            item.ConcurrencyToken =
                Guid.NewGuid();
        }

        /*
         * Compatibility/query projection only.
         * ComplianceCalendarItem remains authoritative.
         */
        assessment.AssessmentDate =
            request.StartAtUtc;

        AdvanceAssessment(
            assessment,
            current.UserId,
            now);

        var detail =
            new
            {
                request.StartAtUtc,
                request.EndAtUtc,
                TimeZoneId =
                    normalizedItemTimeZoneId,

                request.IsAllDay,

                ConflictOverride =
                    request.AllowConflictOverride,

                OverrideReason =
                    Normalize(
                        request.OverrideReason,
                        4000),

                preview.ResourceConflicts,
                preview.CapacityConflicts
            };

        AddCalendarHistory(
            db,
            item,
            current,
            organizationId,
            request.AllowConflictOverride &&
            preview.HasBlockingConflicts
                ? action + "WithConflictOverride"
                : action,
            detail,
            now);

        AddAudit(
            db,
            item.Id,
            "AssessmentSchedule",
            assessment.Id,
            item.Id,
            current,
            organizationId,
            request.AllowConflictOverride &&
            preview.HasBlockingConflicts
                ? action + "WithConflictOverride"
                : action,
            detail,
            now);

        AddAssessmentRevision(
            db,
            assessment,
            item,
            current,
            organizationId,
            action,
            request.OverrideReason,
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return await ToScheduleResultAsync(
            db,
            assessmentId,
            item,
            cancellationToken);
    }

    public async Task<AssessmentScheduleResult>
        CancelScheduleAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancelAssessmentScheduleRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Calendar.Manage);

        var reason =
            Normalize(
                request.Reason,
                4000);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw Validation(
                "scheduling.cancel.reason_required",
                "Cancelling an Assessment schedule requires a reason.");
        }

        var assessment =
            await db.Assessments
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "scheduling.assessment.not_found",
                    "Assessment was not found.");

        RequireMutableAssessment(
            assessment);

        RequireAssessmentConcurrency(
            assessment,
            request.ExpectedAssessmentConcurrencyToken);

        var item =
            await FindCanonicalScheduleAsync(
                db,
                assessmentId,
                tracking: true,
                cancellationToken)
            ?? throw NotFound(
                "scheduling.calendar.not_found",
                "The Assessment has no canonical schedule.");

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedCalendarConcurrencyToken,
            "Assessment schedule");

        if (item.IsArchived)
        {
            throw Conflict(
                "scheduling.calendar.archived",
                "An archived canonical Assessment schedule requires explicit reconciliation.");
        }

        if (
            string.Equals(
                item.Status,
                CalendarItemStatuses.Completed,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduling.calendar.completed",
                "A completed Assessment schedule cannot be cancelled.");
        }

        if (
            string.Equals(
                item.Status,
                CalendarItemStatuses.Cancelled,
                StringComparison.Ordinal))
        {
            return await ToScheduleResultAsync(
                db,
                assessmentId,
                item,
                cancellationToken);
        }

        var now =
            DateTime.UtcNow;

        item.Status =
            CalendarItemStatuses.Cancelled;

        item.CancelledAtUtc =
            now;

        item.CancelledByUserId =
            current.UserId;

        item.UpdatedAtUtc =
            now;

        item.UpdatedByUserId =
            current.UserId;

        item.ConcurrencyToken =
            Guid.NewGuid();

        /*
         * Projection follows canonical schedule state.
         * The durable Calendar row remains for history.
         */
        assessment.AssessmentDate =
            null;

        AdvanceAssessment(
            assessment,
            current.UserId,
            now);

        var detail =
            new
            {
                Reason = reason,
                item.StartAtUtc,
                EndAtUtc =
                    item.DueAtUtc
            };

        AddCalendarHistory(
            db,
            item,
            current,
            organizationId,
            "AssessmentScheduleCancelled",
            detail,
            now);

        AddAudit(
            db,
            item.Id,
            "AssessmentSchedule",
            assessment.Id,
            item.Id,
            current,
            organizationId,
            "AssessmentScheduleCancelled",
            detail,
            now);

        AddAssessmentRevision(
            db,
            assessment,
            item,
            current,
            organizationId,
            "AssessmentScheduleCancelled",
            reason,
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return await ToScheduleResultAsync(
            db,
            assessmentId,
            item,
            cancellationToken);
    }

    /*
     * Called by WorkManagement when a new canonical
     * AssessmentResourceAssignment is created.
     *
     * No Calendar permission is required merely to enforce
     * the invariant. Calendar.Manage is required by the
     * caller only when overriding an actual conflict.
     */
    public async Task<
        IReadOnlyList<CalendarResourceConflictResult>>
        FindAssignmentConflictsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid userId,
            DateTime assignmentStartUtc,
            DateTime? assignmentEndUtc,
            CancellationToken cancellationToken = default)
    {
        _ =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var settings =
            await GetSettingsEntityAsync(
                db,
                organizationId,
                tracking: false,
                cancellationToken);

        if (
            settings is not null &&
            !settings.BlockResourceConflicts)
        {
            return Array.Empty<
                CalendarResourceConflictResult>();
        }

        var targetSchedule =
            await FindCanonicalScheduleAsync(
                db,
                assessmentId,
                tracking: false,
                cancellationToken);

        if (
            targetSchedule is null ||
            targetSchedule.IsArchived ||
            string.Equals(
                targetSchedule.Status,
                CalendarItemStatuses.Cancelled,
                StringComparison.Ordinal) ||
            !targetSchedule.StartAtUtc.HasValue ||
            !targetSchedule.DueAtUtc.HasValue)
        {
            return Array.Empty<
                CalendarResourceConflictResult>();
        }

        if (
            !WindowOverlaps(
                assignmentStartUtc,
                assignmentEndUtc,
                targetSchedule.StartAtUtc.Value,
                targetSchedule.DueAtUtc.Value))
        {
            return Array.Empty<
                CalendarResourceConflictResult>();
        }

        return await FindConflictsForUsersAsync(
            db,
            assessmentId,
            targetSchedule.Id,
            targetSchedule.StartAtUtc.Value,
            targetSchedule.DueAtUtc.Value,
            new[]
            {
                userId
            },
            cancellationToken);
    }

    private async Task<AssessmentSchedulePreviewResult>
        PreviewCoreAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid? currentCalendarItemId,
            DateTime startAtUtc,
            DateTime endAtUtc,
            CancellationToken cancellationToken)
    {
        var settings =
            await GetSettingsEntityAsync(
                db,
                organizationId,
                tracking: false,
                cancellationToken);

        if (settings is not null)
        {
            ValidatePersistedSettings(
                settings);
        }

        var capacityTimeZoneId =
            settings?.TimeZoneId ??
            "UTC";

        var capacityTimeZone =
            Rule(
                () =>
                    CalendarSchedulingRules
                        .ResolveTimeZone(
                            capacityTimeZoneId));

        var targetAssignments =
            await db
                .Set<AssessmentResourceAssignment>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsActive)
                .ToListAsync(
                    cancellationToken);

        var relevantUserIds =
            targetAssignments
                .Where(
                    assignment =>
                        WindowOverlaps(
                            assignment.EffectiveFromUtc,
                            assignment.EffectiveToUtc,
                            startAtUtc,
                            endAtUtc))
                .Select(
                    assignment =>
                        assignment.AssignedUserId)
                .Distinct()
                .ToArray();

        var resourceConflicts =
            await FindConflictsForUsersAsync(
                db,
                assessmentId,
                currentCalendarItemId,
                startAtUtc,
                endAtUtc,
                relevantUserIds,
                cancellationToken);

        var capacityConflicts =
            new List<
                CalendarCapacityConflictResult>();

        if (
            settings?
                .MaximumAssessmentsPerDay
                is int maximum)
        {
            var activeSchedules =
                await LoadActiveCanonicalSchedulesAsync(
                    db,
                    cancellationToken);

            var localDates =
                Rule(
                    () =>
                        CalendarSchedulingRules
                            .EnumerateLocalDates(
                                startAtUtc,
                                endAtUtc,
                                capacityTimeZone));

            foreach (var localDate in localDates)
            {
                var dayRange =
                    Rule(
                        () =>
                            CalendarSchedulingRules
                                .GetUtcDayRange(
                                    localDate,
                                    capacityTimeZone));

                var existingCount =
                    activeSchedules
                        .Where(
                            item =>
                                item.AssessmentId !=
                                    assessmentId &&
                                item.StartAtUtc.HasValue &&
                                item.DueAtUtc.HasValue &&
                                CalendarSchedulingRules
                                    .Overlaps(
                                        item.StartAtUtc.Value,
                                        item.DueAtUtc.Value,
                                        dayRange.StartUtc,
                                        dayRange.EndUtc))
                        .Select(
                            item =>
                                item.AssessmentId!.Value)
                        .Distinct()
                        .Count();

                if (existingCount >= maximum)
                {
                    capacityConflicts.Add(
                        new CalendarCapacityConflictResult(
                            localDate,
                            existingCount,
                            maximum));
                }
            }
        }

        var blockResourceConflicts =
            settings?.BlockResourceConflicts ??
            true;

        return new AssessmentSchedulePreviewResult(
            assessmentId,
            startAtUtc,
            endAtUtc,
            capacityTimeZoneId,
            resourceConflicts,
            capacityConflicts,
            capacityConflicts.Count > 0 ||
            (
                blockResourceConflicts &&
                resourceConflicts.Count > 0
            ));
    }

    private async Task<
        IReadOnlyList<CalendarResourceConflictResult>>
        FindConflictsForUsersAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid? currentCalendarItemId,
            DateTime startAtUtc,
            DateTime endAtUtc,
            IReadOnlyCollection<Guid> userIds,
            CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return Array.Empty<
                CalendarResourceConflictResult>();
        }

        var ids =
            userIds
                .Distinct()
                .ToArray();

        var otherAssignments =
            await db
                .Set<AssessmentResourceAssignment>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId !=
                            assessmentId &&
                        x.IsActive &&
                        ids.Contains(
                            x.AssignedUserId))
                .ToListAsync(
                    cancellationToken);

        if (otherAssignments.Count == 0)
        {
            return Array.Empty<
                CalendarResourceConflictResult>();
        }

        var schedules =
            await LoadActiveCanonicalSchedulesAsync(
                db,
                cancellationToken);

        var scheduleByAssessment =
            schedules
                .Where(
                    x =>
                        x.AssessmentId.HasValue &&
                        x.Id != currentCalendarItemId)
                .ToDictionary(
                    x => x.AssessmentId!.Value);

        var conflicts =
            new List<
                CalendarResourceConflictResult>();

        foreach (var assignment in otherAssignments)
        {
            if (
                !scheduleByAssessment.TryGetValue(
                    assignment.AssessmentId,
                    out var schedule) ||
                !schedule.StartAtUtc.HasValue ||
                !schedule.DueAtUtc.HasValue)
            {
                continue;
            }

            if (
                !WindowOverlaps(
                    assignment.EffectiveFromUtc,
                    assignment.EffectiveToUtc,
                    schedule.StartAtUtc.Value,
                    schedule.DueAtUtc.Value))
            {
                continue;
            }

            if (
                !CalendarSchedulingRules.Overlaps(
                    startAtUtc,
                    endAtUtc,
                    schedule.StartAtUtc.Value,
                    schedule.DueAtUtc.Value))
            {
                continue;
            }

            conflicts.Add(
                new CalendarResourceConflictResult(
                    assignment.AssignedUserId,
                    assignment.AssessmentId,
                    schedule.Id,
                    schedule.StartAtUtc.Value,
                    schedule.DueAtUtc.Value));
        }

        return conflicts
            .DistinctBy(
                x => new
                {
                    x.UserId,
                    x.OtherAssessmentId,
                    x.OtherCalendarItemId
                })
            .OrderBy(x => x.StartAtUtc)
            .ThenBy(x => x.UserId)
            .ToArray();
    }

    private static bool WindowOverlaps(
        DateTime assignmentStartUtc,
        DateTime? assignmentEndUtc,
        DateTime scheduleStartUtc,
        DateTime scheduleEndUtc)
    {
        var normalizedStart =
            assignmentStartUtc.Kind ==
                DateTimeKind.Utc
                ? assignmentStartUtc
                : assignmentStartUtc
                    .ToUniversalTime();

        var normalizedEnd =
            assignmentEndUtc.HasValue
                ? (
                    assignmentEndUtc.Value.Kind ==
                        DateTimeKind.Utc
                        ? assignmentEndUtc.Value
                        : assignmentEndUtc.Value
                            .ToUniversalTime()
                )
                : (DateTime?)null;

        return
            normalizedStart < scheduleEndUtc &&
            (
                !normalizedEnd.HasValue ||
                normalizedEnd.Value >
                    scheduleStartUtc
            );
    }

    private async Task<
        IReadOnlyList<ComplianceCalendarItem>>
        LoadActiveCanonicalSchedulesAsync(
            TenantDbContext db,
            CancellationToken cancellationToken)
    {
        var candidates =
            await db
                .Set<ComplianceCalendarItem>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.SourceType ==
                            CalendarSourceTypes.Assessment &&
                        x.SourceStableKey != null &&
                        !x.IsArchived &&
                        x.Status !=
                            CalendarItemStatuses.Cancelled &&
                        x.StartAtUtc.HasValue &&
                        x.DueAtUtc.HasValue)
                .ToListAsync(
                    cancellationToken);

        var canonical =
            candidates
                .Where(IsCanonicalAssessmentSchedule)
                .ToArray();

        var ambiguous =
            canonical
                .Where(x => x.AssessmentId.HasValue)
                .GroupBy(
                    x => x.AssessmentId!.Value)
                .FirstOrDefault(
                    group =>
                        group.Count() > 1);

        if (ambiguous is not null)
        {
            throw Conflict(
                "scheduling.authority.ambiguous",
                "Multiple authoritative Assessment schedule records exist. Scheduling fails closed until the conflict is reconciled.");
        }

        return canonical;
    }

    private static bool IsCanonicalAssessmentSchedule(
        ComplianceCalendarItem item)
    {
        return
            item.AssessmentId.HasValue &&
            item.SourceId ==
                item.AssessmentId &&
            string.Equals(
                item.SourceStableKey,
                CalendarSchedulingRules
                    .AssessmentStableKey(
                        item.AssessmentId.Value),
                StringComparison.Ordinal);
    }

    private async Task<ComplianceCalendarItem?>
        FindCanonicalScheduleAsync(
            TenantDbContext db,
            Guid assessmentId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        var stableKey =
            CalendarSchedulingRules
                .AssessmentStableKey(
                    assessmentId);

        IQueryable<ComplianceCalendarItem> query =
            db.Set<ComplianceCalendarItem>()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.SourceType ==
                            CalendarSourceTypes.Assessment &&
                        x.SourceId ==
                            assessmentId &&
                        x.SourceStableKey ==
                            stableKey);

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        var candidates =
            await query
                .Take(2)
                .ToListAsync(
                    cancellationToken);

        if (candidates.Count > 1)
        {
            throw Conflict(
                "scheduling.authority.ambiguous",
                "Multiple authoritative Assessment schedule records exist. Scheduling writes fail closed until the conflict is reconciled.");
        }

        return candidates.SingleOrDefault();
    }

    private static async Task
        RequireAssessmentExistsAsync(
            TenantDbContext db,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var exists =
            await db.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (!exists)
        {
            throw NotFound(
                "scheduling.assessment.not_found",
                "Assessment was not found.");
        }
    }

    private static void RequireMutableAssessment(
        Assessment assessment)
    {
        if (assessment.IsFinalized)
        {
            throw Conflict(
                "scheduling.assessment.finalized",
                "Finalized Assessments are immutable.");
        }
    }

    private static void RequireAssessmentConcurrency(
        Assessment assessment,
        Guid expected)
    {
        if (
            expected == Guid.Empty ||
            assessment.ConcurrencyToken != expected)
        {
            throw Conflict(
                "scheduling.assessment.concurrency",
                "The Assessment changed after it was loaded.");
        }
    }

    private static void RequireConcurrency(
        Guid actual,
        Guid? expected,
        string resourceName)
    {
        if (
            !expected.HasValue ||
            expected.Value == Guid.Empty ||
            actual != expected.Value)
        {
            throw Conflict(
                "scheduling.concurrency",
                $"{resourceName} changed after it was loaded.");
        }
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            Guid? assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
                ?? throw Unauthorized(
                    "scheduling.context.required",
                    "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "scheduling.context.target_mismatch",
                "The requested Organization does not match the active Target Organization.");
        }

        if (
            assessmentId.HasValue &&
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId.Value)
        {
            throw Forbidden(
                "scheduling.context.assessment_mismatch",
                "The active security context is scoped to another Assessment.");
        }

        return current;
    }

    private static void RequirePermission(
        ActiveSecurityContext current,
        string permission)
    {
        if (!current.HasPermission(permission))
        {
            throw Forbidden(
                "scheduling.permission.denied",
                $"The active security context does not grant '{permission}'.");
        }
    }

    private static void ValidatePersistedSettings(
        CalendarSchedulingSettings settings)
    {
        try
        {
            CalendarSchedulingRules
                .ValidateDailyCapacity(
                    settings.MaximumAssessmentsPerDay);

            _ =
                CalendarSchedulingRules
                    .ResolveTimeZone(
                        settings.TimeZoneId);
        }
        catch (ArgumentException exception)
        {
            throw Conflict(
                "scheduling.settings.invalid",
                "Persisted scheduling settings are invalid and must be reconciled.",
                exception);
        }
    }

    private static CalendarSchedulingSettingsResult
        DefaultSettings(
            Guid organizationId)
    {
        return new CalendarSchedulingSettingsResult(
            null,
            organizationId,
            null,
            "UTC",
            true,
            null);
    }

    private static CalendarSchedulingSettingsResult
        ToSettingsResult(
            CalendarSchedulingSettings settings)
    {
        return new CalendarSchedulingSettingsResult(
            settings.Id,
            settings.TargetOrganizationId,
            settings.MaximumAssessmentsPerDay,
            settings.TimeZoneId,
            settings.BlockResourceConflicts,
            settings.ConcurrencyToken);
    }

    private static async Task<
        CalendarSchedulingSettings?>
        GetSettingsEntityAsync(
            TenantDbContext db,
            Guid organizationId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        IQueryable<CalendarSchedulingSettings> query =
            db.Set<CalendarSchedulingSettings>()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId);

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        return await query
            .SingleOrDefaultAsync(
                cancellationToken);
    }

    private static async Task<AssessmentScheduleResult>
        ToScheduleResultAsync(
            TenantDbContext db,
            Guid assessmentId,
            ComplianceCalendarItem item,
            CancellationToken cancellationToken)
    {
        if (
            !item.StartAtUtc.HasValue ||
            !item.DueAtUtc.HasValue)
        {
            throw Conflict(
                "scheduling.calendar.invalid",
                "The canonical Assessment schedule has no valid interval.");
        }

        var assessmentToken =
            await db.Assessments
                .AsNoTracking()
                .Where(
                    x => x.Id == assessmentId)
                .Select(
                    x => x.ConcurrencyToken)
                .SingleAsync(
                    cancellationToken);

        var users =
            await db
                .Set<AssessmentResourceAssignment>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsActive)
                .Select(
                    x => x.AssignedUserId)
                .Distinct()
                .OrderBy(x => x)
                .ToArrayAsync(
                    cancellationToken);

        return new AssessmentScheduleResult(
            assessmentId,
            item.Id,
            item.StartAtUtc.Value,
            item.DueAtUtc.Value,
            item.TimeZoneId,
            item.IsAllDay,
            item.Status,
            users,
            assessmentToken,
            item.ConcurrencyToken);
    }

    private static void AdvanceAssessment(
        Assessment assessment,
        Guid userId,
        DateTime now)
    {
        assessment.VersionNumber =
            checked(
                assessment.VersionNumber + 1);

        assessment.UpdatedByUserId =
            userId;

        assessment.UpdatedAtUtc =
            now;

        assessment.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void AddAssessmentRevision(
        TenantDbContext db,
        Assessment assessment,
        ComplianceCalendarItem item,
        ActiveSecurityContext current,
        Guid organizationId,
        string eventType,
        string? reason,
        DateTime now)
    {
        db.Set<AssessmentRevision>()
            .Add(
                new AssessmentRevision
                {
                    AssessmentId =
                        assessment.Id,

                    VersionNumber =
                        assessment.VersionNumber,

                    EventType =
                        eventType,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                assessment.Id,
                                assessment.Name,
                                assessment.AssessmentDate,
                                assessment.Status,
                                assessment.IsFinalized,
                                assessment.VersionNumber,

                                Schedule =
                                    new
                                    {
                                        CalendarItemId =
                                            item.Id,

                                        item.StartAtUtc,

                                        EndAtUtc =
                                            item.DueAtUtc,

                                        item.TimeZoneId,
                                        item.IsAllDay,
                                        item.Status,
                                        item.SourceType,
                                        item.SourceId,
                                        item.SourceStableKey,
                                        item.ConcurrencyToken
                                    }
                            }),

                    Reason =
                        Normalize(
                            reason,
                            4000),

                    ChangedByUserId =
                        current.UserId,

                    TargetOrganizationId =
                        organizationId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    AccessPath =
                        current.AccessPath.ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    OccurredAtUtc =
                        now
                });
    }

    private static void AddCalendarHistory(
        TenantDbContext db,
        ComplianceCalendarItem item,
        ActiveSecurityContext current,
        Guid organizationId,
        string action,
        object? detail,
        DateTime now)
    {
        db.Set<ComplianceCalendarHistory>()
            .Add(
                new ComplianceCalendarHistory
                {
                    CalendarItemId =
                        item.Id,

                    Action =
                        action,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                item.Id,
                                item.AssessmentId,
                                item.Title,
                                item.KindKey,
                                item.Status,
                                item.PriorityKey,
                                item.SourceType,
                                item.SourceId,
                                item.SourceStableKey,
                                item.StartAtUtc,
                                item.DueAtUtc,
                                item.IsAllDay,
                                item.TimeZoneId,
                                item.CancelledAtUtc,
                                item.CancelledByUserId,
                                item.ConcurrencyToken
                            }),

                    DetailJson =
                        detail is null
                            ? null
                            : JsonSerializer.Serialize(
                                detail),

                    ActorUserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    TargetOrganizationId =
                        organizationId,

                    AccessPath =
                        current.AccessPath.ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    CreatedAtUtc =
                        now
                });
    }

    internal static void AddAudit(
        TenantDbContext db,
        Guid entityId,
        string entityType,
        Guid? assessmentId,
        Guid? calendarItemId,
        ActiveSecurityContext current,
        Guid organizationId,
        string action,
        object? detail,
        DateTime? occurredAtUtc = null)
    {
        db.Set<CalendarSchedulingAuditEvent>()
            .Add(
                new CalendarSchedulingAuditEvent
                {
                    EntityId =
                        entityId,

                    EntityType =
                        entityType,

                    AssessmentId =
                        assessmentId,

                    CalendarItemId =
                        calendarItemId,

                    Action =
                        action,

                    DetailJson =
                        detail is null
                            ? null
                            : JsonSerializer.Serialize(
                                detail),

                    ActorUserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    TargetOrganizationId =
                        organizationId,

                    AccessPath =
                        current.AccessPath.ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    CreatedAtUtc =
                        occurredAtUtc ??
                        DateTime.UtcNow
                });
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
            throw Conflict(
                "scheduling.concurrency",
                "Scheduling state changed concurrently. Reload before retrying.",
                exception);
        }
        catch (DbUpdateException exception)
            when (
                exception.InnerException
                    is PostgresException postgres &&
                postgres.SqlState ==
                    PostgresErrorCodes.UniqueViolation)
        {
            throw Conflict(
                "scheduling.authority.concurrent_conflict",
                "A concurrent operation created conflicting canonical scheduling state.",
                exception);
        }
    }

    private static void Rule(
        Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException exception)
        {
            throw Validation(
                "scheduling.validation",
                exception.Message,
                exception);
        }
    }

    private static T Rule<T>(
        Func<T> action)
    {
        try
        {
            return action();
        }
        catch (ArgumentException exception)
        {
            throw Validation(
                "scheduling.validation",
                exception.Message,
                exception);
        }
    }

    private static string? Normalize(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length > maximumLength ||
            normalized.Any(char.IsControl))
        {
            throw Validation(
                "scheduling.text.invalid",
                "Scheduling text is invalid.");
        }

        return normalized;
    }

    private static CalendarSchedulingTenantException
        Unauthorized(
            string code,
            string message,
            Exception? inner = null)
    {
        return new CalendarSchedulingTenantException(
            StatusCodes.Status401Unauthorized,
            code,
            message,
            inner);
    }

    private static CalendarSchedulingTenantException
        Forbidden(
            string code,
            string message,
            Exception? inner = null)
    {
        return new CalendarSchedulingTenantException(
            StatusCodes.Status403Forbidden,
            code,
            message,
            inner);
    }

    private static CalendarSchedulingTenantException
        NotFound(
            string code,
            string message,
            Exception? inner = null)
    {
        return new CalendarSchedulingTenantException(
            StatusCodes.Status404NotFound,
            code,
            message,
            inner);
    }

    private static CalendarSchedulingTenantException
        Conflict(
            string code,
            string message,
            Exception? inner = null)
    {
        return new CalendarSchedulingTenantException(
            StatusCodes.Status409Conflict,
            code,
            message,
            inner);
    }

    private static CalendarSchedulingTenantException
        Validation(
            string code,
            string message,
            Exception? inner = null)
    {
        return new CalendarSchedulingTenantException(
            StatusCodes.Status400BadRequest,
            code,
            message,
            inner);
    }
}