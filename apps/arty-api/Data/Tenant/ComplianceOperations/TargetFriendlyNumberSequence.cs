namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class TargetFriendlyNumberSequence
{
    public string Prefix { get; set; } =
        string.Empty;

    public long NextValue { get; set; }
}

public static class TargetFriendlyNumberPrefixes
{
    public const string Task = "T";
    public const string Finding = "F";
    public const string Poam = "P";
    public const string Risk = "R";
    public const string Vulnerability = "V";
    public const string ChangeReview = "CR";
    public const string ScheduledReview = "SR";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Task,
                Finding,
                Poam,
                Risk,
                Vulnerability,
                ChangeReview,
                ScheduledReview
            },
            StringComparer.Ordinal);
}