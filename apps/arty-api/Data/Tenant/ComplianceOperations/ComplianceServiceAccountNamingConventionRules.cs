using System.Text.RegularExpressions;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceServiceAccountNamingConventionModes
{
    /*
     * Persisted for backward compatibility with the Step 240 JSON shape.
     * Pattern-level exclusions are intentionally unsupported. Canonical User
     * exceptions belong to the existing governed-exclusion authority.
     */
    public const string Include = "Include";
}

public sealed class ComplianceServiceAccountNamingConventionPattern
{
    public string Mode { get; set; } =
        ComplianceServiceAccountNamingConventionModes.Include;

    public string Pattern { get; set; } = string.Empty;
}

public static class ComplianceServiceAccountNamingConventionRules
{
    public const string SignalKey =
        "naming-convention-deviation";

    private const int MaximumRules = 64;
    private const int MaximumPatternLength = 500;

    // STEP240OBR33CR2B2LR1R5_APPROVED_NAMING_PATTERNS_ONLY
    public static IReadOnlyList<ComplianceServiceAccountNamingConventionPattern>
        Normalize(
            IReadOnlyCollection<ComplianceServiceAccountNamingConventionPattern>? rules,
            bool signalEnabled)
    {
        if (rules is null)
        {
            throw Invalid(
                "collection_required",
                "Naming-convention patterns must be an array.");
        }

        if (rules.Count > MaximumRules)
        {
            throw Invalid(
                "limit_exceeded",
                $"Naming-convention patterns cannot exceed {MaximumRules} entries.");
        }

        var normalized =
            new List<ComplianceServiceAccountNamingConventionPattern>();

        var unique =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rule in rules)
        {
            if (rule is null)
            {
                throw Invalid(
                    "entry_required",
                    "Naming-convention pattern entries cannot be null.");
            }

            var mode = rule.Mode?.Trim() ?? string.Empty;
            var pattern = rule.Pattern?.Trim() ?? string.Empty;

            if (
                !string.Equals(
                    mode,
                    ComplianceServiceAccountNamingConventionModes.Include,
                    StringComparison.Ordinal))
            {
                throw Invalid(
                    "mode_invalid",
                    "Pattern-level naming exclusions are not supported. Use Governed Exclusions for approved account exceptions.");
            }

            if (pattern.Length == 0 || pattern.Length > MaximumPatternLength)
            {
                throw Invalid(
                    "pattern_invalid",
                    $"Naming-convention patterns must contain 1-{MaximumPatternLength} characters.");
            }

            try
            {
                _ = new Regex(
                    pattern,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(100));
            }
            catch (ArgumentException)
            {
                throw Invalid(
                    "pattern_invalid",
                    "Naming-convention configuration contains an invalid regular expression.");
            }

            if (!unique.Add(pattern))
            {
                throw Invalid(
                    "pattern_duplicate",
                    "Approved naming-convention patterns must be unique.");
            }

            normalized.Add(
                new ComplianceServiceAccountNamingConventionPattern
                {
                    Mode = ComplianceServiceAccountNamingConventionModes.Include,
                    Pattern = pattern
                });
        }

        if (signalEnabled && normalized.Count == 0)
        {
            throw Invalid(
                "pattern_required",
                "Enable the naming-convention deviation signal only after configuring at least one approved naming pattern.");
        }

        return normalized
            .OrderBy(
                value => value.Pattern,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>
    /// Approved patterns define valid UPN-local-part formats. A canonical User
    /// that does not match an approved pattern raises the deviation signal.
    /// Account-specific exceptions are handled only by Governed Exclusions.
    /// Missing UPN is absence of evidence, not evidence of a naming deviation.
    /// </summary>
    public static bool IsDeviation(
        string? userPrincipalName,
        IReadOnlyCollection<ComplianceServiceAccountNamingConventionPattern>? rules)
    {
        if (
            string.IsNullOrWhiteSpace(userPrincipalName) ||
            rules is null ||
            rules.Count == 0)
        {
            return false;
        }

        var at = userPrincipalName.IndexOf('@');
        var localPart =
            (at > 0 ? userPrincipalName[..at] : userPrincipalName).Trim();

        if (localPart.Length == 0)
        {
            return false;
        }

        var approved = rules
            .Where(
                value =>
                    string.Equals(
                        value.Mode,
                        ComplianceServiceAccountNamingConventionModes.Include,
                        StringComparison.Ordinal))
            .ToArray();

        if (approved.Length == 0)
        {
            return false;
        }

        return !approved.Any(
            value => Matches(localPart, value.Pattern));
    }

    private static bool Matches(string value, string pattern) =>
        new Regex(
            pattern,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100))
        .IsMatch(value);

    private static ComplianceOperationsSettingsValidationException Invalid(
        string suffix,
        string message) =>
        new(
            "compliance.settings.service_accounts.naming_convention." + suffix,
            message);
}
