using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed partial class
    ComplianceOperationsInventoryIngestionTenantService
{
    private async Task
        EvaluateUnauthorizedSoftwareAfterPersistenceAsync(
            Guid targetOrganizationId,
            string objectKind,
            Guid? canonicalObjectId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        if (!canonicalObjectId.HasValue)
        {
            return;
        }

        if (
            objectKind is not
                ComplianceOperationsSourceObjectKinds.SoftwareInstallation
                and not
                ComplianceOperationsSourceObjectKinds.SoftwareProduct
                and not
                ComplianceOperationsSourceObjectKinds.SoftwareVersion
                and not
                ComplianceOperationsSourceObjectKinds.Device)
        {
            return;
        }

        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            try
            {
                var service =
                    new ComplianceOperationsUnauthorizedSoftwareAutomationService();

                switch (objectKind)
                {
                    case ComplianceOperationsSourceObjectKinds
                        .SoftwareInstallation:

                        await service.EvaluateInstallationAsync(
                            _db,
                            targetOrganizationId,
                            canonicalObjectId.Value,
                            evaluatedAtUtc,
                            cancellationToken);

                        break;

                    case ComplianceOperationsSourceObjectKinds
                        .SoftwareProduct:

                        await service.EvaluateProductAsync(
                            _db,
                            targetOrganizationId,
                            canonicalObjectId.Value,
                            evaluatedAtUtc,
                            cancellationToken);

                        break;

                    case ComplianceOperationsSourceObjectKinds
                        .SoftwareVersion:

                        await service.EvaluateVersionAsync(
                            _db,
                            targetOrganizationId,
                            canonicalObjectId.Value,
                            evaluatedAtUtc,
                            cancellationToken);

                        break;

                    case ComplianceOperationsSourceObjectKinds
                        .Device:

                        await service.EvaluateDeviceAsync(
                            _db,
                            targetOrganizationId,
                            canonicalObjectId.Value,
                            evaluatedAtUtc,
                            cancellationToken);

                        break;
                }

                await _db.SaveChangesAsync(
                    cancellationToken);

                return;
            }
            catch (DbUpdateException exception)
                when (
                    attempt == 0 &&
                    IsUniqueConstraintViolation(
                        exception))
            {
                _db.ChangeTracker.Clear();
            }
        }

        throw new InvalidOperationException(
            "Unauthorized Software automation could not converge after an idempotency race.");
    }

    private async Task
        EvaluateUnauthorizedSoftwareAfterReconciliationAsync(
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
                ComplianceOperationsSyncScopes.Software,
                StringComparison.Ordinal))
        {
            return;
        }

        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            try
            {
                var service =
                    new ComplianceOperationsUnauthorizedSoftwareAutomationService();

                await service.EvaluateTargetAsync(
                    _db,
                    run.TargetOrganizationId,
                    evaluatedAtUtc,
                    cancellationToken);

                await _db.SaveChangesAsync(
                    cancellationToken);

                return;
            }
            catch (DbUpdateException exception)
                when (
                    attempt == 0 &&
                    IsUniqueConstraintViolation(
                        exception))
            {
                _db.ChangeTracker.Clear();
            }
        }

        throw new InvalidOperationException(
            "Unauthorized Software reconciliation automation could not converge after an idempotency race.");
    }
}