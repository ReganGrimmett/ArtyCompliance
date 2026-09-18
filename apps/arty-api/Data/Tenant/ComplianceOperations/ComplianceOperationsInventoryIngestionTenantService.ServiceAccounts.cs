using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed partial class
    ComplianceOperationsInventoryIngestionTenantService
{
    private async Task
        ReevaluateServiceAccountAfterPersistenceAsync(
            Guid targetOrganizationId,
            string objectKind,
            Guid? canonicalObjectId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        if (
            !canonicalObjectId.HasValue ||
            canonicalObjectId.Value ==
                Guid.Empty)
        {
            return;
        }

        Guid? userId =
            null;

        if (
            string.Equals(
                objectKind,
                ComplianceOperationsSourceObjectKinds.User,
                StringComparison.Ordinal))
        {
            userId =
                canonicalObjectId.Value;
        }
        else if (
            string.Equals(
                objectKind,
                ComplianceOperationsSourceObjectKinds
                    .PrivilegedAssignment,
                StringComparison.Ordinal))
        {
            userId =
                await _db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                canonicalObjectId.Value)
                    .Select(
                        value =>
                            (Guid?)value.ComplianceUserId)
                    .SingleOrDefaultAsync(
                        cancellationToken);
        }
        else
        {
            return;
        }

        if (!userId.HasValue)
        {
            return;
        }

        var rules =
            await LoadCurrentServiceAccountRulesAsync(
                targetOrganizationId,
                cancellationToken);

        var evaluator =
            new ComplianceOperationsServiceAccountDetectionService();

        var changed =
            await evaluator.EvaluateUserAsync(
                _db,
                targetOrganizationId,
                userId.Value,
                rules,
                suppliedSignals:
                    null,
                replacingUserBindingId:
                    null,
                evaluatedAtUtc,
                cancellationToken);

        if (changed)
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
    }

    private async Task
        ReevaluateServiceAccountsAfterReconciliationAsync(
            ComplianceSourceSyncRun run,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        if (
            run.Mode is not
                ComplianceOperationsSyncModes.Full and not
                ComplianceOperationsSyncModes.Manual)
        {
            return;
        }

        if (
            !string.Equals(
                run.ScopeKey,
                ComplianceOperationsSyncScopes.Users,
                StringComparison.Ordinal) &&
            !string.Equals(
                run.ScopeKey,
                ComplianceOperationsSyncScopes
                    .PrivilegedAccess,
                StringComparison.Ordinal))
        {
            return;
        }

        var rules =
            await LoadCurrentServiceAccountRulesAsync(
                run.TargetOrganizationId,
                cancellationToken);

        var evaluator =
            new ComplianceOperationsServiceAccountDetectionService();

        var changed =
            await evaluator.EvaluateTargetAsync(
                _db,
                run.TargetOrganizationId,
                rules,
                evaluatedAtUtc,
                cancellationToken);

        if (changed)
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
    }

    private async Task<
        ComplianceServiceAccountRulesConfiguration>
        LoadCurrentServiceAccountRulesAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var settings =
            new ComplianceOperationsSettingsTenantService(
                _db);

        var section =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .ServiceAccountRules,
                "Service Account Rules",
                cancellationToken);

        return section.Configuration
            .Deserialize<
                ComplianceServiceAccountRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)
            ??
            throw Invalid(
                "compliance.inventory.service_account.rules_invalid",
                "Service-account detection rules could not be deserialized.");
    }
}