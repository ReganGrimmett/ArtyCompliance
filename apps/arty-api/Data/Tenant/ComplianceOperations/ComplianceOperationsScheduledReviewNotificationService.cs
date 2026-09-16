using System.Data;
using System.Globalization;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceScheduledReviewNotificationStages
{
    public const string Reminder =
        "Reminder";

    public const string Due =
        "Due";

    public const string Overdue =
        "Overdue";

    public const string Escalation =
        "Escalation";
}

public static class
    ComplianceScheduledReviewNotificationAudiences
{
    public const string Reviewers =
        "Reviewers";

    public const string Escalation =
        "Escalation";
}

public sealed record
    ComplianceScheduledReviewNotificationStage(
        string StageKey,
        string KindKey,
        string SeverityKey,
        string Audience,
        int? ReminderOffsetDays = null);

public static class
    ComplianceScheduledReviewNotificationRules
{
    private const string DedupePrefix =
        "compliance-scheduled-review";

    public static IReadOnlyList<int>
        ParseReminderOffsetsDays(
            string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<int>();
        }

        try
        {
            var values =
                JsonSerializer.Deserialize<int[]>(
                    json)
                ??
                Array.Empty<int>();

            if (
                values.Any(
                    value =>
                        value < 0 ||
                        value > 3650))
            {
                throw new InvalidOperationException(
                    "Scheduled Review reminder offsets must be between zero and 3650 days.");
            }

            return values
                .Distinct()
                .OrderBy(
                    value =>
                        value)
                .ToArray();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "Scheduled Review reminder offsets are not valid JSON.",
                exception);
        }
    }

    public static IReadOnlyList<
        ComplianceScheduledReviewNotificationStage>
        ResolveStages(
            ComplianceScheduledReview review,
            DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(
            review);

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Scheduled Review notification evaluation time must be UTC.",
                nameof(nowUtc));
        }

        if (
            ComplianceOperationsScheduledReviewStatuses
                .IsTerminal(
                    review.Status))
        {
            return Array.Empty<
                ComplianceScheduledReviewNotificationStage>();
        }

        var stages =
            new List<
                ComplianceScheduledReviewNotificationStage>();

        /*
         * Pre-due reminders are not backfilled after the due date.
         * When multiple historical offsets are already eligible, emit
         * only the nearest currently relevant reminder window instead
         * of flooding the reviewer with every missed reminder.
         *
         * Offset zero is represented by the canonical Due stage.
         */
        if (nowUtc < review.DueAtUtc)
        {
            var reminderOffset =
                ParseReminderOffsetsDays(
                        review.ReminderOffsetsDaysJson)
                    .Where(
                        value =>
                            value > 0 &&
                            nowUtc >=
                            review.DueAtUtc
                                .AddDays(
                                    -value))
                    .OrderBy(
                        value =>
                            value)
                    .Select(
                        value =>
                            (int?)value)
                    .FirstOrDefault();

            if (reminderOffset.HasValue)
            {
                stages.Add(
                    new(
                        ComplianceScheduledReviewNotificationStages
                            .Reminder,
                        "ScheduledReviewReminder",
                        "Information",
                        ComplianceScheduledReviewNotificationAudiences
                            .Reviewers,
                        reminderOffset));
            }
        }

        /*
         * Due is a one-day window. Once a review is materially overdue,
         * the Overdue stage supersedes stale Due messaging.
         */
        if (
            nowUtc >= review.DueAtUtc &&
            nowUtc <
                review.DueAtUtc.AddDays(1))
        {
            stages.Add(
                new(
                    ComplianceScheduledReviewNotificationStages
                        .Due,
                    "ScheduledReviewDue",
                    "Warning",
                    ComplianceScheduledReviewNotificationAudiences
                        .Reviewers));
        }

        if (
            nowUtc >=
            review.DueAtUtc.AddDays(1))
        {
            stages.Add(
                new(
                    ComplianceScheduledReviewNotificationStages
                        .Overdue,
                    "ScheduledReviewOverdue",
                    "Warning",
                    ComplianceScheduledReviewNotificationAudiences
                        .Reviewers));
        }

        if (
            review.EscalateDaysPastDue.HasValue &&
            nowUtc >=
            review.DueAtUtc.AddDays(
                review.EscalateDaysPastDue.Value))
        {
            stages.Add(
                new(
                    ComplianceScheduledReviewNotificationStages
                        .Escalation,
                    "ScheduledReviewEscalation",
                    "Warning",
                    ComplianceScheduledReviewNotificationAudiences
                        .Escalation));
        }

        return stages;
    }

    public static string BuildDedupeKey(
        Guid scheduledReviewId,
        ComplianceScheduledReviewNotificationStage
            stage)
    {
        if (scheduledReviewId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scheduledReviewId));
        }

        ArgumentNullException.ThrowIfNull(
            stage);

        var stageSuffix =
            stage.ReminderOffsetDays.HasValue
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"{stage.StageKey.ToLowerInvariant()}:{stage.ReminderOffsetDays.Value}")
                : stage.StageKey
                    .ToLowerInvariant();

        return
            $"{DedupePrefix}:{scheduledReviewId:N}:{stageSuffix}";
    }
}

public sealed record
    ComplianceScheduledReviewNotificationProcessingResult(
        int Examined,
        int StagesEvaluated,
        int NotificationsCreated,
        int EventsCreated);

internal sealed record
    ScheduledReviewNotificationOneResult(
        bool Examined,
        int StagesEvaluated,
        int NotificationsCreated,
        int EventsCreated)
{
    public static ScheduledReviewNotificationOneResult
        NoOp { get; } =
        new(
            false,
            0,
            0,
            0);
}

public sealed class
    ComplianceOperationsScheduledReviewNotificationService
{
    private const int MaximumAttempts =
        3;

    private const string NotificationScopeKey =
        "ComplianceOperations";

    private const string SystemAccessPath =
        "System";

    private static readonly IReadOnlySet<string>
        ReviewerResolutionSources =
            new HashSet<string>(
                new[]
                {
                    "PrimaryReviewer",
                    "BackupReviewer",
                    "ReviewerRole"
                },
                StringComparer.Ordinal);

    private static readonly IReadOnlySet<string>
        EscalationResolutionSources =
            new HashSet<string>(
                new[]
                {
                    "EscalationManager",
                    "EscalationRole",
                    "GlobalEscalation"
                },
                StringComparer.Ordinal);

    private readonly ComplianceOperationsRecipientAuthority
        _reviewerAuthority;

    private readonly ComplianceOperationsRecipientAuthority
        _escalationAuthority;

    public ComplianceOperationsScheduledReviewNotificationService(
        ArtyDbContext controlDb)
    {
        ArgumentNullException.ThrowIfNull(
            controlDb);

        _reviewerAuthority =
            new ComplianceOperationsRecipientAuthority(
                controlDb,
                P.ScheduledReviews.Execute);

        _escalationAuthority =
            new ComplianceOperationsRecipientAuthority(
                controlDb,
                P.ScheduledReviews.View);
    }

    public async Task<
        ComplianceScheduledReviewNotificationProcessingResult>
        ProcessAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime nowUtc,
            int maximumReviews = 100,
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
                "Scheduled Review notification processing time must be UTC.",
                nameof(nowUtc));
        }

        if (
            maximumReviews < 1 ||
            maximumReviews > 1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumReviews));
        }

        /*
         * Evaluate active run plans in memory first. This avoids
         * repeatedly selecting an arbitrary fixed prefix of future
         * reviews and starving a later review whose large reminder
         * offset has already become actionable.
         */
        var activeReviews =
            await db
                .Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        (
                            value.Status ==
                                ComplianceOperationsScheduledReviewStatuses
                                    .Pending ||
                            value.Status ==
                                ComplianceOperationsScheduledReviewStatuses
                                    .InProgress
                        ))
                .OrderBy(
                    value =>
                        value.DueAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var reviewIds =
            activeReviews
                .Where(
                    review =>
                        ComplianceScheduledReviewNotificationRules
                            .ResolveStages(
                                review,
                                nowUtc)
                            .Count > 0)
                .Take(
                    maximumReviews)
                .Select(
                    review =>
                        review.Id)
                .ToArray();

        var examined =
            0;

        var stagesEvaluated =
            0;

        var notificationsCreated =
            0;

        var eventsCreated =
            0;

        foreach (var reviewId in reviewIds)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var result =
                await ProcessOneWithRetryAsync(
                    db,
                    targetOrganizationId,
                    reviewId,
                    nowUtc,
                    cancellationToken);

            if (!result.Examined)
            {
                continue;
            }

            examined++;

            stagesEvaluated +=
                result.StagesEvaluated;

            notificationsCreated +=
                result.NotificationsCreated;

            eventsCreated +=
                result.EventsCreated;
        }

        return new(
            examined,
            stagesEvaluated,
            notificationsCreated,
            eventsCreated);
    }

    private async Task<
        ScheduledReviewNotificationOneResult>
        ProcessOneWithRetryAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid reviewId,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        Exception? finalException =
            null;

        for (
            var attempt = 1;
            attempt <= MaximumAttempts;
            attempt++)
        {
            try
            {
                return await ProcessOneAsync(
                    db,
                    targetOrganizationId,
                    reviewId,
                    nowUtc,
                    cancellationToken);
            }
            catch (Exception exception)
                when (
                    !cancellationToken
                        .IsCancellationRequested &&
                    IsRetryable(
                        exception))
            {
                finalException =
                    exception;

                db.ChangeTracker.Clear();

                if (attempt < MaximumAttempts)
                {
                    await Task.Delay(
                        TimeSpan.FromMilliseconds(
                            25 * attempt),
                        cancellationToken);
                }
            }
        }

        throw new InvalidOperationException(
            "Scheduled Review notification reconciliation did not converge after the allowed retry attempts.",
            finalException);
    }

    private async Task<
        ScheduledReviewNotificationOneResult>
        ProcessOneAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid reviewId,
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
            var review =
                await db
                    .Set<ComplianceScheduledReview>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                reviewId &&
                            value.TargetOrganizationId ==
                                targetOrganizationId,
                        cancellationToken);

            if (
                review is null ||
                ComplianceOperationsScheduledReviewStatuses
                    .IsTerminal(
                        review.Status))
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(
                        cancellationToken);
                }

                return ScheduledReviewNotificationOneResult
                    .NoOp;
            }

            var stages =
                ComplianceScheduledReviewNotificationRules
                    .ResolveStages(
                        review,
                        nowUtc);

            if (stages.Count == 0)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(
                        cancellationToken);
                }

                return ScheduledReviewNotificationOneResult
                    .NoOp;
            }

            var recipients =
                await db
                    .Set<ComplianceScheduledReviewRecipient>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ScheduledReviewId ==
                                review.Id)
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

            var notificationsCreated =
                0;

            var eventsCreated =
                0;

            foreach (var stage in stages)
            {
                var principals =
                    SelectPrincipals(
                        recipients,
                        stage.Audience);

                var authority =
                    string.Equals(
                        stage.Audience,
                        ComplianceScheduledReviewNotificationAudiences
                            .Escalation,
                        StringComparison.Ordinal)
                        ? _escalationAuthority
                        : _reviewerAuthority;

                var resolvedUsers =
                    principals.Count == 0
                        ? Array.Empty<Guid>()
                        : (
                            await authority
                                .ResolveEligibleUsersAsync(
                                    principals,
                                    targetOrganizationId,
                                    review.ScopeKey,
                                    cancellationToken)
                        ).ToArray();

                var dedupeKey =
                    ComplianceScheduledReviewNotificationRules
                        .BuildDedupeKey(
                            review.Id,
                            stage);

                var existingRecipients =
                    resolvedUsers.Length == 0
                        ? Array.Empty<Guid>()
                        : await db
                            .Set<TenantNotification>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    value.DedupeKey ==
                                        dedupeKey &&
                                    resolvedUsers.Contains(
                                        value.RecipientUserId))
                            .Select(
                                value =>
                                    value.RecipientUserId)
                            .ToArrayAsync(
                                cancellationToken);

                var existingSet =
                    existingRecipients.ToHashSet();

                var newRecipients =
                    resolvedUsers
                        .Where(
                            value =>
                                !existingSet.Contains(
                                    value))
                        .Distinct()
                        .OrderBy(
                            value =>
                                value)
                        .ToArray();

                foreach (
                    var recipientUserId
                    in newRecipients)
                {
                    db.Set<TenantNotification>()
                        .Add(
                            new TenantNotification
                            {
                                TargetOrganizationId =
                                    targetOrganizationId,

                                RecipientUserId =
                                    recipientUserId,

                                AssessmentId =
                                    null,

                                ScopeKey =
                                    NotificationScopeKey,

                                KindKey =
                                    stage.KindKey,

                                SeverityKey =
                                    stage.SeverityKey,

                                Title =
                                    $"{review.FriendlyNumber} - {review.Title}",

                                Body =
                                    BuildBody(
                                        review,
                                        stage),

                                SourceType =
                                    ComplianceOperationsScheduledReviewNotificationContracts
                                        .SourceType,

                                SourceId =
                                    review.Id,

                                SourceVersionId =
                                    review.ScheduleVersionId,

                                SourceStableKey =
                                    review.FriendlyNumber,

                                DedupeKey =
                                    dedupeKey,

                                AvailableAtUtc =
                                    nowUtc,

                                ExpiresAtUtc =
                                    null,

                                ReadAtUtc =
                                    null,

                                DismissedAtUtc =
                                    null,

                                WithdrawnAtUtc =
                                    null,

                                ActorOrganizationId =
                                    null,

                                AccessPath =
                                    SystemAccessPath,

                                Designation =
                                    null,

                                AccessGrantId =
                                    null,

                                CreatedAtUtc =
                                    nowUtc,

                                UpdatedAtUtc =
                                    null,

                                ConcurrencyToken =
                                    Guid.NewGuid()
                            });
                }

                if (newRecipients.Length == 0)
                {
                    continue;
                }

                notificationsCreated +=
                    newRecipients.Length;

                db.Set<ComplianceScheduledReviewEvent>()
                    .Add(
                        new ComplianceScheduledReviewEvent
                        {
                            Id =
                                Guid.NewGuid(),

                            TargetOrganizationId =
                                targetOrganizationId,

                            ScheduledReviewId =
                                review.Id,

                            ScheduledReviewItemId =
                                null,

                            EventType =
                                ComplianceOperationsScheduledReviewEventTypes
                                    .NotificationEmitted,

                            UserId =
                                null,

                            ActorOrganizationId =
                                null,

                            AccessPath =
                                SystemAccessPath,

                            Designation =
                                null,

                            AccessGrantId =
                                null,

                            Reason =
                                null,

                            DetailsJson =
                                JsonSerializer.Serialize(
                                    new
                                    {
                                        stage =
                                            stage.StageKey,

                                        reminderOffsetDays =
                                            stage.ReminderOffsetDays,

                                        dedupeKey,

                                        configuredPrincipalCount =
                                            principals.Count,

                                        resolvedUserCount =
                                            resolvedUsers.Length,

                                        createdNotificationCount =
                                            newRecipients.Length
                                    }),

                            OccurredAtUtc =
                                nowUtc
                        });

                eventsCreated++;
            }

            await db.SaveChangesAsync(
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return new(
                true,
                stages.Count,
                notificationsCreated,
                eventsCreated);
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

    private static IReadOnlyList<
        ComplianceSettingsPrincipalReference>
        SelectPrincipals(
            IReadOnlyList<
                ComplianceScheduledReviewRecipient>
                recipients,
            string audience)
    {
        var allowedSources =
            string.Equals(
                audience,
                ComplianceScheduledReviewNotificationAudiences
                    .Escalation,
                StringComparison.Ordinal)
                ? EscalationResolutionSources
                : ReviewerResolutionSources;

        return recipients
            .Where(
                recipient =>
                    recipient.ResolutionSource
                        .Split(
                            '+',
                            StringSplitOptions.RemoveEmptyEntries |
                            StringSplitOptions.TrimEntries)
                        .Any(
                            source =>
                                allowedSources.Contains(
                                    source)))
            .Select(
                recipient =>
                    new ComplianceSettingsPrincipalReference
                    {
                        Kind =
                            recipient.PrincipalKind,

                        OrganizationId =
                            recipient
                                .PrincipalOrganizationId,

                        Id =
                            recipient.PrincipalId
                    })
            .GroupBy(
                value =>
                    new
                    {
                        value.Kind,
                        value.OrganizationId,
                        value.Id
                    })
            .Select(
                group =>
                    group.First())
            .ToArray();
    }

    private static string BuildBody(
        ComplianceScheduledReview review,
        ComplianceScheduledReviewNotificationStage
            stage) =>
        stage.StageKey switch
        {
            ComplianceScheduledReviewNotificationStages
                .Reminder =>
                $"Scheduled Review {review.FriendlyNumber} is due in {stage.ReminderOffsetDays} day(s).",

            ComplianceScheduledReviewNotificationStages
                .Due =>
                $"Scheduled Review {review.FriendlyNumber} is due today.",

            ComplianceScheduledReviewNotificationStages
                .Overdue =>
                $"Scheduled Review {review.FriendlyNumber} is overdue and requires completion.",

            ComplianceScheduledReviewNotificationStages
                .Escalation =>
                $"Scheduled Review {review.FriendlyNumber} reached its configured overdue escalation threshold.",

            _ =>
                $"Scheduled Review {review.FriendlyNumber} requires attention."
        };

    private static bool IsRetryable(
        Exception exception)
    {
        if (
            exception is PostgresException postgres &&
            postgres.SqlState is
                "40001" or
                "40P01" or
                "23505")
        {
            return true;
        }

        return
            exception.InnerException is not null &&
            IsRetryable(
                exception.InnerException);
    }
}