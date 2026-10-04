using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Poam;
using Arty.Application.OperatingCalendar;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.OperatingCalendar;

public sealed partial class CalendarTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public CalendarTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext;
    }

    public async Task<IReadOnlyList<ComplianceCalendarItem>>
        ListAsync(
            TenantDbContext db,
            Guid organizationId,
            DateTime rangeStartUtc,
            DateTime rangeEndUtc,
            Guid? assessmentId = null,
            bool includeArchived = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        rangeStartUtc =
            rangeStartUtc.ToUniversalTime();

        rangeEndUtc =
            rangeEndUtc.ToUniversalTime();

        if (rangeEndUtc < rangeStartUtc)
        {
            throw Validation(
                "Calendar range end must not precede range start.");
        }

        var query =
            db.Set<ComplianceCalendarItem>()
                .AsNoTracking()
                .Where(
                    x =>
                        (x.DueAtUtc.HasValue &&
                         x.DueAtUtc.Value >= rangeStartUtc &&
                         x.DueAtUtc.Value <= rangeEndUtc) ||
                        (x.StartAtUtc.HasValue &&
                         x.StartAtUtc.Value >= rangeStartUtc &&
                         x.StartAtUtc.Value <= rangeEndUtc));

        if (assessmentId.HasValue)
        {
            query =
                query.Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId.Value);
        }

        if (!includeArchived)
        {
            query =
                query.Where(
                    x => !x.IsArchived);
        }

        return await query
            .OrderBy(
                x =>
                    x.DueAtUtc ??
                    x.StartAtUtc)
            .ThenBy(x => x.Title)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<ComplianceCalendarItem?>
        GetAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        return await db
            .Set<ComplianceCalendarItem>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == itemId,
                cancellationToken);
    }

    public async Task<CalendarItemResult>
        CreateAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateCalendarItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        await ValidateAssessmentAsync(
            db,
            request.AssessmentId,
            requireMutable: true,
            cancellationToken);

        ValidateDates(
            request.StartAtUtc,
            request.DueAtUtc);

        ValidateRecurrence(
            request.RecurrenceRule,
            request.RecurrenceAnchorUtc);

        var sourceType =
            RequireText(
                request.SourceType,
                nameof(request.SourceType),
                100);

                if (
            string.Equals(
                sourceType,
                CalendarSourceTypes.Assessment,
                StringComparison.Ordinal))
        {
            throw Validation(
                "Assessment schedules must be created through the dedicated scheduling API.");
        }
await ValidateSourceAsync(
            db,
            request.AssessmentId,
            sourceType,
            request.SourceId,
            request.SourceVersionId,
            cancellationToken);

        var item =
            new ComplianceCalendarItem
            {
                AssessmentId =
                    request.AssessmentId,

                Title =
                    RequireText(
                        request.Title,
                        nameof(request.Title),
                        500),

                Description =
                    OptionalText(
                        request.Description,
                        8000),

                KindKey =
                    RequireText(
                        request.KindKey,
                        nameof(request.KindKey),
                        100),

                Status =
                    CalendarItemStatuses.Scheduled,

                PriorityKey =
                    NormalizePriority(
                        request.PriorityKey),

                SourceType =
                    sourceType,

                SourceId =
                    request.SourceId,

                SourceVersionId =
                    request.SourceVersionId,

                SourceStableKey =
                    OptionalText(
                        request.SourceStableKey,
                        300),

                StartAtUtc =
                    request.StartAtUtc?
                        .ToUniversalTime(),

                DueAtUtc =
                    request.DueAtUtc?
                        .ToUniversalTime(),

                IsAllDay =
                    request.IsAllDay,

                TimeZoneId =
                    RequireText(
                        request.TimeZoneId,
                        nameof(request.TimeZoneId),
                        200),

                RecurrenceRule =
                    OptionalText(
                        request.RecurrenceRule,
                        2000),

                RecurrenceAnchorUtc =
                    request.RecurrenceAnchorUtc?
                        .ToUniversalTime(),

                OwnerUserId =
                    request.OwnerUserId,

                OwnerRoleKey =
                    OptionalText(
                        request.OwnerRoleKey,
                        200),

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ComplianceCalendarItem>()
            .Add(item);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "Created",
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<CalendarItemResult>
        UpdateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            UpdateCalendarItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

                if (
            string.Equals(
                item.SourceType,
                CalendarSourceTypes.Assessment,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "Assessment schedules must be changed through the dedicated scheduling API.");
        }
await ValidateAssessmentAsync(
            db,
            item.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireMutable(item);

        ValidateDates(
            request.StartAtUtc,
            request.DueAtUtc);

        ValidateRecurrence(
            request.RecurrenceRule,
            request.RecurrenceAnchorUtc);

        item.Title =
            RequireText(
                request.Title,
                nameof(request.Title),
                500);

        item.Description =
            OptionalText(
                request.Description,
                8000);

        item.PriorityKey =
            NormalizePriority(
                request.PriorityKey);

        item.StartAtUtc =
            request.StartAtUtc?
                .ToUniversalTime();

        item.DueAtUtc =
            request.DueAtUtc?
                .ToUniversalTime();

        item.IsAllDay =
            request.IsAllDay;

        item.TimeZoneId =
            RequireText(
                request.TimeZoneId,
                nameof(request.TimeZoneId),
                200);

        item.RecurrenceRule =
            OptionalText(
                request.RecurrenceRule,
                2000);

        item.RecurrenceAnchorUtc =
            request.RecurrenceAnchorUtc?
                .ToUniversalTime();

        item.OwnerUserId =
            request.OwnerUserId;

        item.OwnerRoleKey =
            OptionalText(
                request.OwnerRoleKey,
                200);

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "Updated",
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<CalendarItemResult>
        TransitionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            TransitionCalendarItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

                if (
            string.Equals(
                item.SourceType,
                CalendarSourceTypes.Assessment,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "Assessment schedules must be changed through the dedicated scheduling API.");
        }
await ValidateAssessmentAsync(
            db,
            item.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (item.IsArchived)
        {
            throw Conflict(
                "Archived calendar items cannot transition.");
        }

        var toState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        var fromState =
            item.Status;

        if (!CalendarLifecycleRules.CanTransition(
                fromState,
                toState))
        {
            throw Conflict(
                $"Calendar item cannot transition from '{fromState}' to '{toState}'.");
        }

        var now =
            DateTime.UtcNow;

        item.Status =
            toState;

        if (toState ==
            CalendarItemStatuses.Completed)
        {
            item.CompletedAtUtc =
                now;

            item.CompletedByUserId =
                current.UserId;

            item.CancelledAtUtc =
                null;

            item.CancelledByUserId =
                null;
        }
        else if (toState ==
                 CalendarItemStatuses.Cancelled)
        {
            item.CancelledAtUtc =
                now;

            item.CancelledByUserId =
                current.UserId;

            item.CompletedAtUtc =
                null;

            item.CompletedByUserId =
                null;
        }
        else
        {
            item.CompletedAtUtc =
                null;

            item.CompletedByUserId =
                null;

            item.CancelledAtUtc =
                null;

            item.CancelledByUserId =
                null;
        }

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "LifecycleTransition",
            new
            {
                FromState = fromState,
                ToState = toState,
                Comment =
                    OptionalText(
                        request.Comment,
                        2000)
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<CalendarItemResult>
        ArchiveAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            ArchiveCalendarItemRequest request,
            bool restore,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

                if (
            string.Equals(
                item.SourceType,
                CalendarSourceTypes.Assessment,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "Assessment schedules must be changed through the dedicated scheduling API.");
        }
await ValidateAssessmentAsync(
            db,
            item.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (restore && !item.IsArchived)
        {
            throw Conflict(
                "Calendar item is not archived.");
        }

        if (!restore && item.IsArchived)
        {
            throw Conflict(
                "Calendar item is already archived.");
        }

        item.IsArchived =
            !restore;

        item.ArchivedAtUtc =
            restore
                ? null
                : DateTime.UtcNow;

        item.ArchivedByUserId =
            restore
                ? null
                : current.UserId;

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            restore
                ? "Restored"
                : "Archived",
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<IReadOnlyList<ComplianceCalendarReminder>>
        ListRemindersAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireItemAsync(
            db,
            itemId,
            cancellationToken);

        return await db
            .Set<ComplianceCalendarReminder>()
            .AsNoTracking()
            .Where(
                x =>
                    x.CalendarItemId ==
                    itemId)
            .OrderByDescending(
                x => x.OffsetMinutes)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<ComplianceCalendarReminder>
        AddReminderAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            CreateCalendarReminderRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

        await ValidateAssessmentAsync(
            db,
            item.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedItemConcurrencyToken);

        RequireMutable(item);

        if (request.OffsetMinutes < 0)
        {
            throw Validation(
                "Reminder offset cannot be negative.");
        }

        var channel =
            RequireText(
                request.ChannelKey,
                nameof(request.ChannelKey),
                50);

        if (!CalendarReminderChannels.All.Contains(
                channel))
        {
            throw Validation(
                $"Unsupported reminder channel '{channel}'.");
        }

        var duplicate =
            await db
                .Set<ComplianceCalendarReminder>()
                .AnyAsync(
                    x =>
                        x.CalendarItemId ==
                            item.Id &&
                        x.OffsetMinutes ==
                            request.OffsetMinutes &&
                        x.ChannelKey ==
                            channel &&
                        x.RecipientUserId ==
                            request.RecipientUserId,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "An equivalent reminder already exists.");
        }

        var reminder =
            new ComplianceCalendarReminder
            {
                CalendarItemId =
                    item.Id,

                OffsetMinutes =
                    request.OffsetMinutes,

                ChannelKey =
                    channel,

                RecipientUserId =
                    request.RecipientUserId,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ComplianceCalendarReminder>()
            .Add(reminder);

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "ReminderCreated",
            new
            {
                reminder.Id,
                reminder.OffsetMinutes,
                reminder.ChannelKey,
                reminder.RecipientUserId
            });

        await SaveAsync(
            db,
            cancellationToken);

        return reminder;
    }

    public async Task RemoveReminderAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid reminderId,
        DeleteCalendarReminderRequest request,
        CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var reminder =
            await db
                .Set<ComplianceCalendarReminder>()
                .SingleOrDefaultAsync(
                    x => x.Id == reminderId,
                    cancellationToken) ??
            throw NotFound(
                "Calendar reminder was not found.");

        var item =
            await RequireItemAsync(
                db,
                reminder.CalendarItemId,
                cancellationToken);

        await ValidateAssessmentAsync(
            db,
            item.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedItemConcurrencyToken);

        RequireMutable(item);

        db.Set<ComplianceCalendarReminder>()
            .Remove(reminder);

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "ReminderRemoved",
            new
            {
                reminder.Id,
                reminder.OffsetMinutes,
                reminder.ChannelKey
            });

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<IReadOnlyList<ComplianceCalendarHistory>>
        GetHistoryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireItemAsync(
            db,
            itemId,
            cancellationToken);

        return await db
            .Set<ComplianceCalendarHistory>()
            .AsNoTracking()
            .Where(
                x =>
                    x.CalendarItemId ==
                    itemId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(
                cancellationToken);
    }

    private static async Task ValidateSourceAsync(
        TenantDbContext db,
        Guid? assessmentId,
        string sourceType,
        Guid? sourceId,
        Guid? sourceVersionId,
        CancellationToken cancellationToken)
    {
        if (sourceType ==
            CalendarSourceTypes.None)
        {
            if (sourceId.HasValue ||
                sourceVersionId.HasValue)
            {
                throw Validation(
                    "Custom calendar items cannot specify a system source ID.");
            }

            return;
        }

        if (sourceType ==
            CalendarSourceTypes.Assessment)
        {
            if (!assessmentId.HasValue ||
                !sourceId.HasValue ||
                sourceId.Value !=
                    assessmentId.Value)
            {
                throw Validation(
                    "Assessment calendar sources must match AssessmentId.");
            }

            return;
        }

        if (sourceType ==
            CalendarSourceTypes.PoamPlan)
        {
            if (!assessmentId.HasValue ||
                !sourceId.HasValue)
            {
                throw Validation(
                    "POA&M plan calendar sources require AssessmentId and SourceId.");
            }

            var exists =
                await db
                    .Set<AssessmentPoamPlan>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                sourceId.Value &&
                            x.AssessmentId ==
                                assessmentId.Value,
                        cancellationToken);

            if (!exists)
            {
                throw NotFound(
                    "POA&M plan calendar source was not found in the assessment.");
            }

            return;
        }

        if (sourceType ==
            CalendarSourceTypes.PoamItem)
        {
            if (!assessmentId.HasValue ||
                !sourceId.HasValue)
            {
                throw Validation(
                    "POA&M item calendar sources require AssessmentId and SourceId.");
            }

            var item =
                await db
                    .Set<AssessmentPoamItem>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                            sourceId.Value,
                        cancellationToken);

            if (item is null)
            {
                throw NotFound(
                    "POA&M item calendar source was not found.");
            }

            var planMatches =
                await db
                    .Set<AssessmentPoamPlan>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                item.PlanId &&
                            x.AssessmentId ==
                                assessmentId.Value,
                        cancellationToken);

            if (!planMatches)
            {
                throw NotFound(
                    "POA&M item calendar source was not found in the assessment.");
            }

            return;
        }

        /*
         * These source types must be created by their
         * owning registry synchronization service.
         * Reject public source spoofing fail-closed.
         */
        if (sourceType is
            CalendarSourceTypes.ManagedDocument or
            CalendarSourceTypes.AccessGrant or
            CalendarSourceTypes.ServiceAgreement)
        {
            throw Validation(
                $"Calendar source type '{sourceType}' requires trusted source synchronization.");
        }

        throw Validation(
            $"Unsupported calendar source type '{sourceType}'.");
    }

    private static async Task ValidateAssessmentAsync(
        TenantDbContext db,
        Guid? assessmentId,
        bool requireMutable,
        CancellationToken cancellationToken)
    {
        if (!assessmentId.HasValue)
        {
            return;
        }

        var assessment =
            await db
                .Set<Assessment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        assessmentId.Value,
                    cancellationToken) ??
            throw NotFound(
                "Assessment was not found.");

        if (requireMutable &&
            assessment.IsFinalized)
        {
            throw Conflict(
                "Finalized assessments are immutable.");
        }
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw new CalendarTenantException(
                StatusCodes.Status401Unauthorized,
                "An active security context is required.");
        }

        if (current.TargetOrganizationId !=
            organizationId)
        {
            throw new CalendarTenantException(
                StatusCodes.Status403Forbidden,
                "The requested organization does not match the active target organization.");
        }

        return current;
    }

    private static async Task<ComplianceCalendarItem>
        RequireItemAsync(
            TenantDbContext db,
            Guid itemId,
            CancellationToken cancellationToken) =>
        await db
            .Set<ComplianceCalendarItem>()
            .SingleOrDefaultAsync(
                x => x.Id == itemId,
                cancellationToken) ??
        throw NotFound(
            "Calendar item was not found.");

    private static void RequireMutable(
        ComplianceCalendarItem item)
    {
        if (item.IsArchived)
        {
            throw Conflict(
                "Archived calendar items are immutable.");
        }
    }

    private static void RequireConcurrency(
        Guid actual,
        Guid expected)
    {
        if (expected == Guid.Empty ||
            actual != expected)
        {
            throw Conflict(
                "The calendar item changed since it was loaded.");
        }
    }

    private static void ValidateDates(
        DateTime? startAtUtc,
        DateTime? dueAtUtc)
    {
        if (!startAtUtc.HasValue &&
            !dueAtUtc.HasValue)
        {
            throw Validation(
                "Calendar items require StartAtUtc, DueAtUtc, or both.");
        }

        if (startAtUtc.HasValue &&
            dueAtUtc.HasValue &&
            dueAtUtc.Value.ToUniversalTime() <
                startAtUtc.Value.ToUniversalTime())
        {
            throw Validation(
                "Calendar due time cannot precede start time.");
        }
    }

    private static void ValidateRecurrence(
        string? recurrenceRule,
        DateTime? recurrenceAnchorUtc)
    {
        if (!CalendarRecurrenceRules.IsSupported(
                recurrenceRule))
        {
            throw Validation(
                "The recurrence rule is not supported.");
        }

        if (!string.IsNullOrWhiteSpace(
                recurrenceRule) &&
            !recurrenceAnchorUtc.HasValue)
        {
            throw Validation(
                "Recurring calendar items require RecurrenceAnchorUtc.");
        }
    }

    private static string NormalizePriority(
        string value)
    {
        var normalized =
            RequireText(
                value,
                nameof(value),
                50);

        if (!CalendarPriorityKeys.All.Contains(
                normalized))
        {
            throw Validation(
                $"Unsupported calendar priority '{normalized}'.");
        }

        return normalized;
    }

    private static void Touch(
        ComplianceCalendarItem item,
        Guid userId)
    {
        item.UpdatedByUserId =
            userId;

        item.UpdatedAtUtc =
            DateTime.UtcNow;

        item.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void AddHistory(
        TenantDbContext db,
        ComplianceCalendarItem item,
        ActiveSecurityContext current,
        Guid targetOrganizationId,
        string action,
        object? detail)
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
                                item.SourceVersionId,
                                item.SourceStableKey,
                                item.StartAtUtc,
                                item.DueAtUtc,
                                item.TimeZoneId,
                                item.RecurrenceRule,
                                item.OwnerUserId,
                                item.OwnerRoleKey,
                                item.IsArchived,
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
                        targetOrganizationId,

                    AccessPath =
                        current.AccessPath.ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    CreatedAtUtc =
                        DateTime.UtcNow
                });
    }

    private static CalendarItemResult ToResult(
        ComplianceCalendarItem item) =>
        new(
            item.Id,
            item.AssessmentId,
            item.Title,
            item.KindKey,
            item.Status,
            item.PriorityKey,
            item.SourceType,
            item.SourceId,
            item.StartAtUtc,
            item.DueAtUtc,
            item.IsArchived,
            item.ConcurrencyToken);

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
            throw new CalendarTenantException(
                StatusCodes.Status409Conflict,
                "The calendar record changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new CalendarTenantException(
                StatusCodes.Status409Conflict,
                "The calendar operation violated a persistence constraint.",
                exception);
        }
    }

    private static string RequireText(
        string? value,
        string fieldName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                $"{fieldName} is required.");
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw Validation(
                $"{fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? OptionalText(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw Validation(
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static CalendarTenantException NotFound(
        string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);

    private static CalendarTenantException Conflict(
        string message) =>
        new(
            StatusCodes.Status409Conflict,
            message);

    private static CalendarTenantException Validation(
        string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);
}

public sealed class CalendarTenantException
    : Exception
{
    public CalendarTenantException(
        int statusCode,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;
    }

    public CalendarTenantException(
        int statusCode,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;
    }

    public int StatusCode { get; }
}