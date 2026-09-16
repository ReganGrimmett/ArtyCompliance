using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewNotificationRulesTests
{
    [Fact]
    public void Reminder_selects_nearest_current_window()
    {
        var due =
            Utc(2026, 10, 10, 12);

        var review =
            Review(
                due,
                "[7,3,1]");

        var stages =
            ComplianceScheduledReviewNotificationRules
                .ResolveStages(
                    review,
                    due.AddDays(-2));

        var reminder =
            Assert.Single(
                stages);

        Assert.Equal(
            ComplianceScheduledReviewNotificationStages
                .Reminder,
            reminder.StageKey);

        Assert.Equal(
            3,
            reminder.ReminderOffsetDays);
    }

    [Fact]
    public void Reminder_is_not_backfilled_after_due()
    {
        var due =
            Utc(2026, 10, 10, 12);

        var stages =
            ComplianceScheduledReviewNotificationRules
                .ResolveStages(
                    Review(
                        due,
                        "[7,3,1]"),
                    due.AddHours(2));

        Assert.DoesNotContain(
            stages,
            value =>
                value.StageKey ==
                ComplianceScheduledReviewNotificationStages
                    .Reminder);
    }

    [Fact]
    public void Due_stage_is_emitted_during_due_day_window()
    {
        var due =
            Utc(2026, 10, 10, 12);

        var stages =
            ComplianceScheduledReviewNotificationRules
                .ResolveStages(
                    Review(
                        due,
                        "[]"),
                    due.AddHours(12));

        Assert.Contains(
            stages,
            value =>
                value.StageKey ==
                ComplianceScheduledReviewNotificationStages
                    .Due);
    }

    [Fact]
    public void Due_stage_is_superseded_once_overdue()
    {
        var due =
            Utc(2026, 10, 10, 12);

        var stages =
            ComplianceScheduledReviewNotificationRules
                .ResolveStages(
                    Review(
                        due,
                        "[]"),
                    due.AddDays(1));

        Assert.DoesNotContain(
            stages,
            value =>
                value.StageKey ==
                ComplianceScheduledReviewNotificationStages
                    .Due);

        Assert.Contains(
            stages,
            value =>
                value.StageKey ==
                ComplianceScheduledReviewNotificationStages
                    .Overdue);
    }

    [Fact]
    public void Escalation_zero_days_can_emit_at_due()
    {
        var due =
            Utc(2026, 10, 10, 12);

        var review =
            Review(
                due,
                "[]");

        review.EscalateDaysPastDue =
            0;

        var stages =
            ComplianceScheduledReviewNotificationRules
                .ResolveStages(
                    review,
                    due);

        Assert.Contains(
            stages,
            value =>
                value.StageKey ==
                ComplianceScheduledReviewNotificationStages
                    .Escalation);
    }

    [Fact]
    public void Terminal_review_has_no_notification_stages()
    {
        var review =
            Review(
                Utc(2026, 10, 10, 12),
                "[7,3,1]");

        review.Status =
            ComplianceOperationsScheduledReviewStatuses
                .Completed;

        Assert.Empty(
            ComplianceScheduledReviewNotificationRules
                .ResolveStages(
                    review,
                    Utc(2026, 10, 20, 12)));
    }

    [Fact]
    public void Dedupe_key_is_stable_and_stage_specific()
    {
        var id =
            Guid.Parse(
                "8cb93d46-5b26-49a4-aa67-9387507ef367");

        var reminder =
            new ComplianceScheduledReviewNotificationStage(
                ComplianceScheduledReviewNotificationStages
                    .Reminder,
                "ScheduledReviewReminder",
                "Information",
                ComplianceScheduledReviewNotificationAudiences
                    .Reviewers,
                3);

        var due =
            new ComplianceScheduledReviewNotificationStage(
                ComplianceScheduledReviewNotificationStages
                    .Due,
                "ScheduledReviewDue",
                "Warning",
                ComplianceScheduledReviewNotificationAudiences
                    .Reviewers);

        Assert.Equal(
            "compliance-scheduled-review:8cb93d465b2649a4aa679387507ef367:reminder:3",
            ComplianceScheduledReviewNotificationRules
                .BuildDedupeKey(
                    id,
                    reminder));

        Assert.NotEqual(
            ComplianceScheduledReviewNotificationRules
                .BuildDedupeKey(
                    id,
                    reminder),
            ComplianceScheduledReviewNotificationRules
                .BuildDedupeKey(
                    id,
                    due));
    }

    [Fact]
    public void Invalid_reminder_plan_fails_closed()
    {
        Assert.Throws<
            InvalidOperationException>(
                () =>
                    ComplianceScheduledReviewNotificationRules
                        .ParseReminderOffsetsDays(
                            """{"bad":true}"""));
    }

    private static ComplianceScheduledReview Review(
        DateTime dueAtUtc,
        string reminderOffsetsJson) =>
        new()
        {
            Id =
                Guid.NewGuid(),

            TargetOrganizationId =
                Guid.NewGuid(),

            FriendlyNumber =
                "SR-000001",

            ReviewScheduleId =
                Guid.NewGuid(),

            ScheduleVersionId =
                Guid.NewGuid(),

            OccurrenceKey =
                "20261001T1200000000000Z",

            Title =
                "User Certification",

            ScopeKey =
                ComplianceScheduledReviewScopeKeys
                    .Users,

            ResponsibilityArea =
                ComplianceScheduledReviewScopeKeys
                    .Users,

            Status =
                ComplianceOperationsScheduledReviewStatuses
                    .Pending,

            ScheduledForUtc =
                dueAtUtc.AddDays(-7),

            DueAtUtc =
                dueAtUtc,

            ReminderOffsetsDaysJson =
                reminderOffsetsJson,

            GeneratedAtUtc =
                dueAtUtc.AddDays(-7),

            ConcurrencyToken =
                Guid.NewGuid(),

            CreatedAtUtc =
                dueAtUtc.AddDays(-7),

            UpdatedAtUtc =
                dueAtUtc.AddDays(-7)
        };

    private static DateTime Utc(
        int year,
        int month,
        int day,
        int hour) =>
        new(
            year,
            month,
            day,
            hour,
            0,
            0,
            DateTimeKind.Utc);
}