using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Arty.Application.OperatingCalendar;
using Microsoft.AspNetCore.Http;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceServiceAccountReviewScheduleInput(
    DateTime ReviewAnchorUtc,
    string ReviewCadenceKey,
    string ExpectedPolicyToken);

public sealed record ComplianceServiceAccountReviewPolicyProjection(
    bool IsConfigured,
    string PolicyToken,
    IReadOnlyList<ComplianceServiceAccountReviewCadenceDefinition> AllowedCadences,
    string? DefaultReviewCadenceKey,
    string? GovernanceExpirationCadenceKey);

public sealed record ComplianceServiceAccountReviewSchedulePreview(
    DateTime ReviewAnchorUtc,
    string ReviewCadenceKey,
    DateTime NextReviewAtUtc,
    DateTime? GovernanceExpiresAtUtc,
    DateTime EvaluatedAtUtc,
    string PolicyToken);

public sealed record ComplianceServiceAccountResolvedReviewPolicy(
    ComplianceServiceAccountReviewPolicyProjection Projection,
    string SnapshotJson);

/// <summary>
/// Resolves only the selected Organization's operational policy. It neither
/// exposes detection exclusions nor mutates policy, inventory, or review history.
/// </summary>
public static class ComplianceServiceAccountReviewScheduling
{
    // STEP240OBR33CR2B2_SERVER_REVIEW_SCHEDULING
    public static async Task<ComplianceServiceAccountResolvedReviewPolicy> LoadPolicyAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (targetOrganizationId == Guid.Empty)
            throw new ArgumentException("A target Organization is required.", nameof(targetOrganizationId));

        var section = await new ComplianceOperationsSettingsTenantService(db)
            .GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys.ServiceAccountRules,
                "Service Account Rules",
                cancellationToken);

        try
        {
            var rules = section.Configuration.Deserialize<ComplianceServiceAccountRulesConfiguration>(
                ComplianceOperationsSettingsDefaults.JsonOptions)
                ?? throw Error(409, "policy.invalid", "Service Account review policy is unavailable.");

            var policy = ComplianceServiceAccountReviewPolicyRules.Normalize(
                rules.AllowedReviewCadenceKeys, rules.DefaultReviewCadenceKey);

            var expiration = NormalizeExpirationCadence(
                rules.GovernanceExpirationCadenceKey, policy.IsConfigured);

            // Version and token detect administrative changes, including changes
            // made while a dialog is open. The target prevents cross-tenant reuse.
            var fingerprintSource = JsonSerializer.Serialize(new
            {
                targetOrganizationId,
                section.Version,
                section.ConcurrencyToken,
                policy.AllowedReviewCadenceKeys,
                policy.DefaultReviewCadenceKey,
                GovernanceExpirationCadenceKey = expiration
            });

            var token = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(fingerprintSource))).ToLowerInvariant();

            var projection = new ComplianceServiceAccountReviewPolicyProjection(
                policy.IsConfigured,
                token,
                ComplianceServiceAccountReviewPolicyRules.SupportedCadences
                    .Where(value => policy.AllowedReviewCadenceKeys.Contains(
                        value.Key, StringComparer.Ordinal))
                    .ToArray(),
                policy.DefaultReviewCadenceKey,
                expiration);

            return new(projection, JsonSerializer.Serialize(new
            {
                SchemaVersion = 1,
                TargetOrganizationId = targetOrganizationId,
                SettingsVersion = section.Version,
                SettingsConcurrencyToken = section.ConcurrencyToken,
                Policy = projection
            }));
        }
        catch (ComplianceOperationsSettingsValidationException)
        {
            throw Error(409, "policy.invalid",
                "Service Account Rules contain an invalid review policy. An authorized administrator must repair it.");
        }
        catch (JsonException)
        {
            throw Error(409, "policy.invalid",
                "Service Account Rules could not be read. No scheduling defaults were assumed.");
        }
    }

    public static async Task<ComplianceServiceAccountReviewPolicyProjection?> ProjectForDetailAsync(
        TenantDbContext db, Guid targetOrganizationId, CancellationToken cancellationToken = default)
    {
        try
        {
            return (await LoadPolicyAsync(db, targetOrganizationId, cancellationToken)).Projection;
        }
        catch (ComplianceOperationsServiceAccountGovernanceException)
        {
            // Preserve the read-only detail surface; no editing policy is fabricated.
            return null;
        }
    }

    public static string? NormalizeExpirationCadence(string? value, bool policyConfigured)
    {
        if (value is null) return null;
        if (!policyConfigured ||
            !ComplianceServiceAccountReviewPolicyRules.SupportedCadences.Any(
                option => string.Equals(option.Key, value, StringComparison.Ordinal)))
        {
            throw new ComplianceOperationsSettingsValidationException(
                "compliance.settings.service_accounts.review_policy.expiration_invalid",
                "Governance expiration must be a supported period and requires a configured review policy.");
        }
        return value;
    }

    public static ComplianceServiceAccountReviewSchedulePreview Calculate(
        ComplianceServiceAccountResolvedReviewPolicy policy,
        ComplianceServiceAccountReviewScheduleInput input,
        DateTime reviewedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(input);
        var current = policy.Projection;
        if (!current.IsConfigured)
            throw Error(422, "policy.unconfigured",
                "Configure allowed review periods and a default in Service Account Rules before saving this workflow.");

        if (string.IsNullOrWhiteSpace(input.ExpectedPolicyToken) ||
            !string.Equals(input.ExpectedPolicyToken, current.PolicyToken, StringComparison.Ordinal))
            throw Error(409, "policy.stale",
                "Service Account Rules changed after this editor opened. Keep your draft, then reload the current policy before submitting again.");

        if (input.ReviewAnchorUtc.Kind != DateTimeKind.Utc ||
            input.ReviewAnchorUtc.TimeOfDay != TimeSpan.Zero ||
            input.ReviewAnchorUtc.Year < 1 ||
            input.ReviewAnchorUtc.Year > 9900)
            throw Error(422, "anchor.invalid",
                "Select a valid review start date. The review anchor must be a UTC calendar date.");

        if (reviewedAtUtc.Kind != DateTimeKind.Utc || reviewedAtUtc.Year > 9900)
            throw Error(422, "reviewed_at.invalid", "The review calculation requires a valid UTC timestamp.");

        var cadence = current.AllowedCadences.SingleOrDefault(
            value => string.Equals(value.Key, input.ReviewCadenceKey, StringComparison.Ordinal))
            ?? throw Error(422, "cadence.not-allowed",
                "Select a review cadence currently allowed by Service Account Rules.");

        // An actual governance review can advance the next due date, but the
        // selected anchor never moves. Reads and previews never persist dates.
        var boundary = input.ReviewAnchorUtc > reviewedAtUtc
            ? input.ReviewAnchorUtc : reviewedAtUtc;

        try
        {
            DateTime? next = CalendarRecurrenceSchedule.GetNextOccurrence(
                input.ReviewAnchorUtc, "UTC", cadence.RecurrenceRule, boundary);

            DateTime? expires = null;
            if (current.GovernanceExpirationCadenceKey is not null)
            {
                var expirationCadence = ComplianceServiceAccountReviewPolicyRules.SupportedCadences
                    .Single(value => value.Key == current.GovernanceExpirationCadenceKey);
                expires = CalendarRecurrenceSchedule.GetNextOccurrence(
                    input.ReviewAnchorUtc, "UTC", expirationCadence.RecurrenceRule, boundary);
            }

            if (next is null || next <= boundary ||
                (current.GovernanceExpirationCadenceKey is not null &&
                 (expires is null || expires <= boundary)))
                throw Error(422, "recurrence.exhausted", "The selected schedule has no subsequent calendar occurrence.");

            return new(input.ReviewAnchorUtc, cadence.Key, next.Value, expires,
                reviewedAtUtc, current.PolicyToken);
        }
        catch (ArgumentException)
        {
            throw Error(422, "recurrence.invalid", "The selected schedule cannot be executed by the Arty calendar.");
        }
        catch (InvalidOperationException)
        {
            throw Error(422, "recurrence.exhausted", "The selected schedule has no subsequent calendar occurrence.");
        }
    }

    public static bool SameSelection(
        ComplianceServiceAccountProfile profile,
        ComplianceServiceAccountReviewScheduleInput input,
        ComplianceServiceAccountResolvedReviewPolicy policy) =>
        profile.ReviewAnchorUtc == input.ReviewAnchorUtc &&
        string.Equals(profile.ReviewCadence, input.ReviewCadenceKey, StringComparison.Ordinal) &&
        string.Equals(profile.ReviewPolicySnapshotJson, policy.SnapshotJson, StringComparison.Ordinal) &&
        profile.NextReviewAtUtc.HasValue;

    public static void Apply(
        ComplianceServiceAccountProfile profile,
        ComplianceServiceAccountReviewSchedulePreview preview,
        ComplianceServiceAccountResolvedReviewPolicy policy)
    {
        profile.ReviewAnchorUtc = preview.ReviewAnchorUtc;
        profile.ReviewCadence = preview.ReviewCadenceKey;
        profile.NextReviewAtUtc = preview.NextReviewAtUtc;
        profile.GovernanceExpiresAtUtc = preview.GovernanceExpiresAtUtc;
        profile.ReviewPolicySnapshotJson = policy.SnapshotJson;
        // ExpirationOrReviewDateUtc is historical data, never an inferred anchor
        // or a provider credential/account-expiration authority.
    }

    private static ComplianceOperationsServiceAccountGovernanceException Error(
        int statusCode, string suffix, string message) =>
        new(statusCode, "service-account.review-schedule." + suffix, message);
}
