namespace Arty.Application.OperatingCalendar;

public static class CalendarItemStatuses
{
    public const string Scheduled =
        "Scheduled";

    public const string Completed =
        "Completed";

    public const string Cancelled =
        "Cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Scheduled,
                Completed,
                Cancelled
            },
            StringComparer.Ordinal);
}

public static class CalendarItemKinds
{
    public const string AssessmentMilestone =
        "AssessmentMilestone";

    public const string PoamCloseout =
        "PoamCloseout";

    public const string PoamItemDue =
        "PoamItemDue";

    public const string DocumentReview =
        "DocumentReview";

    public const string AccessGrantExpiration =
        "AccessGrantExpiration";

    public const string ServiceAgreementExpiration =
        "ServiceAgreementExpiration";

    public const string Custom =
        "Custom";
}

public static class CalendarSourceTypes
{
    public const string None =
        "None";

    public const string Assessment =
        "Assessment";

    public const string PoamPlan =
        "PoamPlan";

    public const string PoamItem =
        "PoamItem";

    public const string ManagedDocument =
        "ManagedDocument";

    public const string AccessGrant =
        "AccessGrant";

    public const string ServiceAgreement =
        "ServiceAgreement";
}

public static class CalendarPriorityKeys
{
    public const string Low =
        "Low";

    public const string Normal =
        "Normal";

    public const string High =
        "High";

    public const string Critical =
        "Critical";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Low,
                Normal,
                High,
                Critical
            },
            StringComparer.Ordinal);
}

public static class CalendarReminderChannels
{
    public const string InApp =
        "InApp";

    public const string Email =
        "Email";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                InApp,
                Email
            },
            StringComparer.Ordinal);
}

public static class CalendarLifecycleRules
{
    public static bool CanTransition(
        string fromState,
        string toState)
    {
        if (string.Equals(
                fromState,
                toState,
                StringComparison.Ordinal))
        {
            return false;
        }

        return fromState switch
        {
            CalendarItemStatuses.Scheduled =>
                toState is
                    CalendarItemStatuses.Completed or
                    CalendarItemStatuses.Cancelled,

            CalendarItemStatuses.Completed =>
                toState ==
                    CalendarItemStatuses.Scheduled,

            CalendarItemStatuses.Cancelled =>
                toState ==
                    CalendarItemStatuses.Scheduled,

            _ => false
        };
    }
}

public static class CalendarRecurrenceRules
{
    private static readonly IReadOnlySet<string>
        SupportedFrequencies =
            new HashSet<string>(
                new[]
                {
                    "DAILY",
                    "WEEKLY",
                    "MONTHLY",
                    "YEARLY"
                },
                StringComparer.Ordinal);

    public static bool IsSupported(
        string? recurrenceRule)
    {
        if (string.IsNullOrWhiteSpace(
                recurrenceRule))
        {
            return true;
        }

        var normalized =
            recurrenceRule.Trim();

        if (normalized.Length > 2000 ||
            normalized.Contains('\r') ||
            normalized.Contains('\n'))
        {
            return false;
        }

        var parts =
            normalized.Split(
                ';',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

        var frequency =
            parts.FirstOrDefault(
                x =>
                    x.StartsWith(
                        "FREQ=",
                        StringComparison.Ordinal));

        if (frequency is null)
        {
            return false;
        }

        return SupportedFrequencies.Contains(
            frequency.Substring(
                "FREQ=".Length));
    }
}