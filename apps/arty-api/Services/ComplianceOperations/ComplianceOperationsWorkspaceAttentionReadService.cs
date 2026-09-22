using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record CompliancePendingChangeCategory(
    string CategoryKey, string DisplayName, int PendingCount);

public sealed record CompliancePendingChangeAttention(
    DateTime EvaluatedAtUtc,
    string BannerScope,
    int PendingCount,
    DateTime? OldestPendingAtUtc,
    IReadOnlyList<CompliancePendingChangeCategory> Categories);

/// <summary>
/// Read-only, subject-authorized projection over canonical Change Reviews.
/// It does not require unrelated inventory-dashboard access, change review state,
/// create sync runs, or disclose the Alert Rules recipient configuration.
/// </summary>
public sealed class ComplianceOperationsWorkspaceAttentionReadService
{
    public async Task<CompliancePendingChangeAttention> ProjectAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        IEnumerable<string> effectivePermissions,
        DateTime evaluatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(effectivePermissions);
        cancellationToken.ThrowIfCancellationRequested();

        if (targetOrganizationId == Guid.Empty)
            throw new ArgumentOutOfRangeException(nameof(targetOrganizationId));
        if (evaluatedAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Attention evaluation time must be UTC.", nameof(evaluatedAtUtc));

        var permissions = effectivePermissions.ToHashSet(StringComparer.Ordinal);
        if (!ComplianceOperationsPermissionCatalog.IsGranted(permissions, P.ChangeReviews.View))
            throw new UnauthorizedAccessException("Change Review view permission is required.");

        var subjects = ComplianceOperationsSettingsDefaults.ReviewScopeKeys
            .Where(subject => ComplianceOperationsPermissionCatalog.CanAccessSubject(
                permissions, P.ChangeReviews.View, subject))
            .ToArray();

        // Read policy from the same target-owned Alert Rules section used by Settings.
        var persisted = await db.Set<ComplianceOperationsSettingsSection>()
            .AsNoTracking()
            .Where(section => section.TargetOrganizationId == targetOrganizationId &&
                section.SectionKey == ComplianceOperationsSettingsSectionKeys.AlertRules)
            .Select(section => section.ConfigurationJson)
            .SingleOrDefaultAsync(cancellationToken);

        var scope = ReadBannerScope(persisted);
        if (subjects.Length == 0)
            return new(evaluatedAtUtc, scope, 0, null, []);

        var grouped = await db.Set<ComplianceChangeReview>()
            .AsNoTracking()
            .Where(review => review.TargetOrganizationId == targetOrganizationId &&
                review.Status == ComplianceOperationsChangeReviewStatuses.Pending &&
                subjects.Contains(review.CategoryKey))
            .GroupBy(review => review.CategoryKey)
            .Select(group => new
            {
                CategoryKey = group.Key,
                Count = group.Count(),
                Oldest = group.Min(review => review.DetectedAtUtc)
            })
            .ToArrayAsync(cancellationToken);

        var categories = grouped
            .OrderBy(row => Array.IndexOf(subjects, row.CategoryKey))
            .Select(row => new CompliancePendingChangeCategory(
                row.CategoryKey, DisplayName(row.CategoryKey), row.Count))
            .ToArray();

        return new(
            evaluatedAtUtc,
            scope,
            categories.Sum(category => category.PendingCount),
            grouped.Length == 0 ? null : grouped.Min(row => row.Oldest),
            categories);
    }

    public static string ReadBannerScope(string? persistedJson)
    {
        if (persistedJson is null)
            return CompliancePendingChangeBannerScopes.Workspace;

        try
        {
            using var document = JsonDocument.Parse(persistedJson);
            var normalized = ComplianceOperationsSettingsSchema.Normalize(
                ComplianceOperationsSettingsSectionKeys.AlertRules, document.RootElement);
            var rules = JsonSerializer.Deserialize<ComplianceAlertRulesConfiguration>(
                normalized.ConfigurationJson, ComplianceOperationsSettingsDefaults.JsonOptions)
                ?? throw new JsonException("Alert Rules are missing.");

            return CompliancePendingChangeBannerScopes.RequireValid(rules.PendingChangeBannerScope);
        }
        catch (JsonException)
        {
            throw new ComplianceOperationsSettingsValidationException(
                "compliance.settings.alert_rules.configuration_invalid",
                "The persisted Alert Rules configuration is invalid.");
        }
    }

    private static string DisplayName(string category) => category switch
    {
        "PrivilegedAccess" => "Privileged Access",
        "ServiceAccounts" => "Service Accounts",
        _ => category
    };
}
