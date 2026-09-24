using Arty.Application.OperatingCalendar;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceServiceAccountReviewCadenceDefinition(
    string Key,
    string Label,
    string RecurrenceRule);

public sealed record ComplianceServiceAccountReviewPolicyValue(
    IReadOnlyList<string> AllowedReviewCadenceKeys,
    string? DefaultReviewCadenceKey)
{
    public bool IsConfigured =>
        AllowedReviewCadenceKeys.Count > 0 &&
        DefaultReviewCadenceKey is not null;
}

public static class ComplianceServiceAccountReviewPolicyRules
{
    // This catalog describes executable choices, not any tenant's policy.
    // Only the tenant-owned settings select allowed choices and a default.
    public static IReadOnlyList<ComplianceServiceAccountReviewCadenceDefinition>
        SupportedCadences { get; } =
        Array.AsReadOnly(
            new[]
            {
                new ComplianceServiceAccountReviewCadenceDefinition(
                    "Weekly", "Weekly", "FREQ=WEEKLY;INTERVAL=1"),
                new ComplianceServiceAccountReviewCadenceDefinition(
                    "Biweekly", "Every two weeks", "FREQ=WEEKLY;INTERVAL=2"),
                new ComplianceServiceAccountReviewCadenceDefinition(
                    "Monthly", "Monthly", "FREQ=MONTHLY;INTERVAL=1"),
                new ComplianceServiceAccountReviewCadenceDefinition(
                    "Quarterly", "Quarterly", "FREQ=MONTHLY;INTERVAL=3"),
                new ComplianceServiceAccountReviewCadenceDefinition(
                    "SemiAnnual", "Every six months", "FREQ=MONTHLY;INTERVAL=6"),
                new ComplianceServiceAccountReviewCadenceDefinition(
                    "Annual", "Annually", "FREQ=YEARLY;INTERVAL=1")
            });

    public static ComplianceServiceAccountReviewPolicyValue Normalize(
        IReadOnlyCollection<string>? allowedReviewCadenceKeys,
        string? defaultReviewCadenceKey)
    {
        if (allowedReviewCadenceKeys is null)
        {
            throw Invalid(
                "collection_required",
                "Allowed review cadences must be an array.");
        }

        if (allowedReviewCadenceKeys.Count > SupportedCadences.Count)
        {
            throw Invalid(
                "limit_exceeded",
                "The review policy contains too many cadence values.");
        }

        var allowed = new HashSet<string>(StringComparer.Ordinal);

        foreach (var key in allowedReviewCadenceKeys)
        {
            var definition = SupportedCadences.SingleOrDefault(
                value => string.Equals(value.Key, key, StringComparison.Ordinal));

            if (definition is null)
            {
                throw Invalid(
                    "cadence_invalid",
                    "The review policy contains an unsupported cadence key.");
            }

            if (!allowed.Add(definition.Key))
            {
                throw Invalid(
                    "cadence_duplicate",
                    "Allowed review cadence keys must be unique.");
            }

            // Do not introduce another recurrence parser or scheduling engine.
            if (!CalendarRecurrenceRules.IsSupported(definition.RecurrenceRule))
            {
                throw Invalid(
                    "cadence_unexecutable",
                    "A selected cadence is unavailable in the Arty calendar.");
            }

            try
            {
                _ = CalendarRecurrenceSchedule.Parse(definition.RecurrenceRule);
            }
            catch (ArgumentException)
            {
                throw Invalid(
                    "cadence_unexecutable",
                    "A selected cadence is unavailable in the Arty calendar.");
            }
        }

        var defaultKey = string.IsNullOrWhiteSpace(defaultReviewCadenceKey)
            ? null
            : defaultReviewCadenceKey.Trim();

        // Historical JSON without these fields stays explicitly unconfigured.
        // Reading or saving unrelated settings must not invent a tenant policy.
        if (allowed.Count == 0 && defaultKey is null)
        {
            return new(Array.Empty<string>(), null);
        }

        if (defaultKey is null)
        {
            throw Invalid(
                "default_required",
                "Select a default review cadence from the allowed cadences.");
        }

        if (!allowed.Contains(defaultKey))
        {
            throw Invalid(
                "default_not_allowed",
                "The default review cadence must be one of the allowed cadences.");
        }

        var canonicalOrder = SupportedCadences
            .Where(value => allowed.Contains(value.Key))
            .Select(value => value.Key)
            .ToArray();

        return new(Array.AsReadOnly(canonicalOrder), defaultKey);
    }

    private static ComplianceOperationsSettingsValidationException Invalid(
        string suffix,
        string message) =>
        new(
            "compliance.settings.service_accounts.review_policy." + suffix,
            message);
}
