using Arty.Application.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed partial class
    ComplianceOperationsInventoryIngestionTenantService
{
    private async Task
        EvaluateDeviceCoverageAfterPersistenceAsync(
            Guid targetOrganizationId,
            string objectKind,
            Guid? canonicalObjectId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        if (
            !string.Equals(
                objectKind,
                ComplianceOperationsSourceObjectKinds.Device,
                StringComparison.Ordinal) ||
            !canonicalObjectId.HasValue)
        {
            return;
        }

        await EvaluateDeviceCoverageWithRetryAsync(
            targetOrganizationId,
            canonicalObjectId.Value,
            evaluatedAtUtc,
            cancellationToken);
    }

    private async Task
        EvaluateDeviceCoverageAfterReconciliationAsync(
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

        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            try
            {
                var service =
                    new
                        ComplianceOperationsDeviceCoverageAutomationService();

                await service.EvaluateTargetAsync(
                    _db,
                    run.TargetOrganizationId,
                    evaluatedAtUtc,
                    cancellationToken);

                await _db.SaveChangesAsync(
                    cancellationToken);

                return;
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException exception)
                when (
                    attempt == 0 &&
                    IsUniqueConstraintViolation(
                        exception))
            {
                /*
                 * A source event and reconciliation worker can discover
                 * the same active coverage condition concurrently.
                 * PostgreSQL's target+ConditionKey unique constraint is
                 * authoritative; reload the winning state and retry.
                 */
                _db.ChangeTracker.Clear();
            }
        }
    }

    private async Task
        EvaluateDeviceCoverageWithRetryAsync(
            Guid targetOrganizationId,
            Guid deviceId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            try
            {
                var service =
                    new
                        ComplianceOperationsDeviceCoverageAutomationService();

                await service.EvaluateDeviceAsync(
                    _db,
                    targetOrganizationId,
                    deviceId,
                    evaluatedAtUtc,
                    cancellationToken);

                await _db.SaveChangesAsync(
                    cancellationToken);

                return;
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException exception)
                when (
                    attempt == 0 &&
                    IsUniqueConstraintViolation(
                        exception))
            {
                _db.ChangeTracker.Clear();
            }
        }
    }
}