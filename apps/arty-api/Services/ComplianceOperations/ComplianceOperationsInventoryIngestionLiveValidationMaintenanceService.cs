using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceOperationsInventoryIngestionLiveValidationState(
        Guid OrganizationId,
        bool AuthorityResolved,
        bool PostgreSqlProvider,
        bool MigrationApplied,
        bool TransactionalIdempotencyValidated,
        bool RollbackValidated,
        bool ConcurrentRaceExecuted,
        bool ConcurrentRaceConverged,
        bool CleanupValidated,
        bool SyntheticPersistenceRetained,
        bool Passed,
        string? FailureCode,
        string? FailureMessage);

public sealed class
    ComplianceOperationsInventoryIngestionLiveValidationMaintenanceService
{
    private const string Step240DMigrationId =
        "20260914221437_Step240DComplianceOperationsInventoryFoundation";

    private readonly ArtyDbContext _controlPlane;
    private readonly TenantDbContextResolver _resolver;

    public
        ComplianceOperationsInventoryIngestionLiveValidationMaintenanceService(
            ArtyDbContext controlPlane,
            TenantDbContextResolver resolver)
    {
        _controlPlane =
            controlPlane ??
            throw new ArgumentNullException(
                nameof(controlPlane));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));
    }

    public async Task<
            IReadOnlyList<
                ComplianceOperationsInventoryIngestionLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Enumerate only Organizations that already possess canonical
         * authority state. Do not use legacy tenant registrations and
         * never establish authority as a validation side effect.
         */
        var targetOrganizationIds =
            await _controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .OrderBy(
                    authority =>
                        authority.OrganizationId)
                .Select(
                    authority =>
                        authority.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var results =
            new List<
                ComplianceOperationsInventoryIngestionLiveValidationState>(
                    targetOrganizationIds.Length);

        foreach (
            var targetOrganizationId
            in targetOrganizationIds)
        {
            results.Add(
                await ValidateOneAsync(
                    targetOrganizationId,
                    cancellationToken));
        }

        return results;
    }

    private async Task<
            ComplianceOperationsInventoryIngestionLiveValidationState>
        ValidateOneAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var authorityResolved = false;
        var postgreSqlProvider = false;
        var migrationApplied = false;
        var transactionalIdempotencyValidated = false;
        var rollbackValidated = false;
        var concurrentRaceExecuted = false;
        var concurrentRaceConverged = false;
        var cleanupValidated = false;

        string? failureCode = null;
        string? failureMessage = null;

        var fixtureRoot =
            $"step240df3-{Guid.NewGuid():N}";

        var rollbackAuthority =
            $"{fixtureRoot}-rollback";

        var concurrentAuthority =
            $"{fixtureRoot}-concurrent";

        var rollbackObjectId =
            $"{fixtureRoot}-rollback-user";

        var concurrentObjectId =
            $"{fixtureRoot}-concurrent-user";

        Guid? rollbackCanonicalUserId = null;
        Guid? concurrentCanonicalUserId = null;

        try
        {
            await using var db =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        targetOrganizationId,
                        cancellationToken);

            authorityResolved = true;

            postgreSqlProvider =
                string.Equals(
                    db.Database.ProviderName,
                    "Npgsql.EntityFrameworkCore.PostgreSQL",
                    StringComparison.Ordinal);

            Require(
                postgreSqlProvider,
                "compliance.inventory.ingestion.live.provider_invalid",
                "The resolved authoritative tenant database is not PostgreSQL.");

            var appliedMigrations =
                await db.Database
                    .GetAppliedMigrationsAsync(
                        cancellationToken);

            migrationApplied =
                appliedMigrations.Contains(
                    Step240DMigrationId,
                    StringComparer.Ordinal);

            Require(
                migrationApplied,
                "compliance.inventory.ingestion.live.migration_missing",
                "The Step 240D inventory migration is not applied to the resolved authority.");

            Require(
                await CountFixtureSourceRowsAsync(
                    db,
                    rollbackAuthority,
                    cancellationToken) == 0,
                "compliance.inventory.ingestion.live.rollback_fixture_collision",
                "Rollback validation fixture source identity already exists.");

            Require(
                await CountFixtureSourceRowsAsync(
                    db,
                    concurrentAuthority,
                    cancellationToken) == 0,
                "compliance.inventory.ingestion.live.concurrent_fixture_collision",
                "Concurrent validation fixture source identity already exists.");

            /*
             * Phase 1 — PostgreSQL sequential idempotency inside a
             * transaction that is always rolled back.
             */
            var rollbackPayload =
                SerializeUserPayload(
                    $"{fixtureRoot} rollback");

            await using (
                var transaction =
                    await db.Database.BeginTransactionAsync(
                        cancellationToken))
            {
                try
                {
                    var service =
                        new ComplianceOperationsInventoryIngestionTenantService(
                            db);

                    var command =
                        new AcceptComplianceSourceObservationCommand(
                            targetOrganizationId,
                            ComplianceOperationsSourceKeys.Entra,
                            rollbackAuthority,
                            ComplianceOperationsSourceObjectKinds.User,
                            rollbackObjectId,
                            $"{fixtureRoot}-same-idempotency",
                            rollbackPayload,
                            SourceModifiedAtUtc:
                                DateTime.UtcNow);

                    var first =
                        await service.AcceptObservationAsync(
                            command,
                            cancellationToken);

                    db.ChangeTracker.Clear();

                    var duplicate =
                        await service.AcceptObservationAsync(
                            command,
                            cancellationToken);

                    rollbackCanonicalUserId =
                        first.CanonicalObjectId;

                    var observationCount =
                        await db
                            .Set<ComplianceSourceObservation>()
                            .AsNoTracking()
                            .CountAsync(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    value.SourceAuthorityKey ==
                                        rollbackAuthority,
                                cancellationToken);

                    var bindingCount =
                        await db
                            .Set<ComplianceSourceBinding>()
                            .AsNoTracking()
                            .CountAsync(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    value.SourceAuthorityKey ==
                                        rollbackAuthority,
                                cancellationToken);

                    var healthCount =
                        await db
                            .Set<ComplianceSourceHealth>()
                            .AsNoTracking()
                            .CountAsync(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    value.SourceAuthorityKey ==
                                        rollbackAuthority,
                                cancellationToken);

                    var userCount =
                        rollbackCanonicalUserId.HasValue
                            ? await db
                                .Set<ComplianceUser>()
                                .AsNoTracking()
                                .CountAsync(
                                    value =>
                                        value.TargetOrganizationId ==
                                            targetOrganizationId &&
                                        value.Id ==
                                            rollbackCanonicalUserId.Value,
                                    cancellationToken)
                            : 0;

                    transactionalIdempotencyValidated =
                        first.CanonicalCreated &&
                        string.Equals(
                            first.Disposition,
                            ComplianceOperationsObservationDispositions.Accepted,
                            StringComparison.Ordinal) &&
                        string.Equals(
                            duplicate.Disposition,
                            ComplianceOperationsObservationDispositions.Duplicate,
                            StringComparison.Ordinal) &&
                        first.ObservationId ==
                            duplicate.ObservationId &&
                        first.SourceBindingId ==
                            duplicate.SourceBindingId &&
                        first.CanonicalObjectId.HasValue &&
                        first.CanonicalObjectId ==
                            duplicate.CanonicalObjectId &&
                        observationCount == 1 &&
                        bindingCount == 1 &&
                        healthCount == 1 &&
                        userCount == 1;

                    Require(
                        transactionalIdempotencyValidated,
                        "compliance.inventory.ingestion.live.transactional_idempotency_invalid",
                        "Sequential PostgreSQL ingestion did not preserve one observation, one source binding, and one canonical user.");

                    await transaction.RollbackAsync(
                        cancellationToken);
                }
                catch
                {
                    try
                    {
                        await transaction.RollbackAsync(
                            cancellationToken);
                    }
                    catch
                    {
                        /*
                         * Preserve the original validation failure.
                         */
                    }

                    throw;
                }
            }

            db.ChangeTracker.Clear();

            var rollbackSourceRows =
                await CountFixtureSourceRowsAsync(
                    db,
                    rollbackAuthority,
                    cancellationToken);

            var rollbackUserRows =
                rollbackCanonicalUserId.HasValue
                    ? await db
                        .Set<ComplianceUser>()
                        .AsNoTracking()
                        .CountAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.Id ==
                                    rollbackCanonicalUserId.Value,
                            cancellationToken)
                    : 0;

            rollbackValidated =
                rollbackSourceRows == 0 &&
                rollbackUserRows == 0;

            Require(
                rollbackValidated,
                "compliance.inventory.ingestion.live.rollback_invalid",
                "Transactional ingestion validation left synthetic persistence behind.");

            /*
             * Phase 2 — actual cross-context race.
             *
             * These are independent authoritative TenantDbContexts.
             * Both workers submit the exact same external observation.
             * PostgreSQL arbitrates uniqueness and the production
             * retry path must converge the loser onto the winner.
             */
            await using var firstRaceDb =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        targetOrganizationId,
                        cancellationToken);

            await using var secondRaceDb =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        targetOrganizationId,
                        cancellationToken);

            var firstRaceService =
                new ComplianceOperationsInventoryIngestionTenantService(
                    firstRaceDb);

            var secondRaceService =
                new ComplianceOperationsInventoryIngestionTenantService(
                    secondRaceDb);

            var concurrentCommand =
                new AcceptComplianceSourceObservationCommand(
                    targetOrganizationId,
                    ComplianceOperationsSourceKeys.Entra,
                    concurrentAuthority,
                    ComplianceOperationsSourceObjectKinds.User,
                    concurrentObjectId,
                    $"{fixtureRoot}-concurrent-idempotency",
                    SerializeUserPayload(
                        $"{fixtureRoot} concurrent"),
                    SourceModifiedAtUtc:
                        DateTime.UtcNow);

            var firstTask =
                firstRaceService.AcceptObservationAsync(
                    concurrentCommand,
                    cancellationToken);

            var secondTask =
                secondRaceService.AcceptObservationAsync(
                    concurrentCommand,
                    cancellationToken);

            concurrentRaceExecuted = true;

            var raceResults =
                await Task.WhenAll(
                    firstTask,
                    secondTask);

            concurrentCanonicalUserId =
                raceResults
                    .Select(
                        result =>
                            result.CanonicalObjectId)
                    .FirstOrDefault(
                        value =>
                            value.HasValue);

            await using var verificationDb =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        targetOrganizationId,
                        cancellationToken);

            var raceObservationCount =
                await verificationDb
                    .Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceAuthorityKey ==
                                concurrentAuthority,
                        cancellationToken);

            var raceBindingCount =
                await verificationDb
                    .Set<ComplianceSourceBinding>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceAuthorityKey ==
                                concurrentAuthority,
                        cancellationToken);

            var raceHealthCount =
                await verificationDb
                    .Set<ComplianceSourceHealth>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceAuthorityKey ==
                                concurrentAuthority,
                        cancellationToken);

            var raceUserCount =
                concurrentCanonicalUserId.HasValue
                    ? await verificationDb
                        .Set<ComplianceUser>()
                        .AsNoTracking()
                        .CountAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.Id ==
                                    concurrentCanonicalUserId.Value,
                            cancellationToken)
                    : 0;

            var acceptedCount =
                raceResults.Count(
                    result =>
                        string.Equals(
                            result.Disposition,
                            ComplianceOperationsObservationDispositions.Accepted,
                            StringComparison.Ordinal));

            var duplicateCount =
                raceResults.Count(
                    result =>
                        string.Equals(
                            result.Disposition,
                            ComplianceOperationsObservationDispositions.Duplicate,
                            StringComparison.Ordinal));

            concurrentRaceConverged =
                raceResults.Length == 2 &&
                acceptedCount == 1 &&
                duplicateCount == 1 &&
                raceResults
                    .Select(
                        result =>
                            result.ObservationId)
                    .Distinct()
                    .Count() == 1 &&
                raceResults
                    .Select(
                        result =>
                            result.SourceBindingId)
                    .Distinct()
                    .Count() == 1 &&
                raceResults
                    .Select(
                        result =>
                            result.CanonicalObjectId)
                    .Distinct()
                    .Count() == 1 &&
                raceObservationCount == 1 &&
                raceBindingCount == 1 &&
                raceHealthCount == 1 &&
                raceUserCount == 1;

            Require(
                concurrentRaceConverged,
                "compliance.inventory.ingestion.live.concurrent_race_invalid",
                "Concurrent PostgreSQL ingestion did not converge to one observation, one source binding, and one canonical user.");
        }
        catch (
            ComplianceOperationsInventoryIngestionLiveValidationException
                exception)
        {
            failureCode =
                exception.Code;

            failureMessage =
                exception.Message;
        }
        catch (Exception exception)
        {
            failureCode =
                "compliance.inventory.ingestion.live.unexpected_failure";

            failureMessage =
                $"{exception.GetType().Name}: {exception.Message}";
        }
        finally
        {
            if (!authorityResolved)
            {
                cleanupValidated = true;
            }
            else
            {
                try
                {
                    cleanupValidated =
                        await CleanupAndVerifyAsync(
                            targetOrganizationId,
                            rollbackAuthority,
                            concurrentAuthority,
                            cancellationToken);
                }
                catch (Exception cleanupException)
                {
                    cleanupValidated = false;

                    if (failureCode is null)
                    {
                        failureCode =
                            "compliance.inventory.ingestion.live.cleanup_failed";

                        failureMessage =
                            $"{cleanupException.GetType().Name}: {cleanupException.Message}";
                    }
                }
            }
        }

        var syntheticPersistenceRetained =
            authorityResolved &&
            !cleanupValidated;

        var passed =
            authorityResolved &&
            postgreSqlProvider &&
            migrationApplied &&
            transactionalIdempotencyValidated &&
            rollbackValidated &&
            concurrentRaceExecuted &&
            concurrentRaceConverged &&
            cleanupValidated &&
            !syntheticPersistenceRetained &&
            failureCode is null;

        return new(
            targetOrganizationId,
            authorityResolved,
            postgreSqlProvider,
            migrationApplied,
            transactionalIdempotencyValidated,
            rollbackValidated,
            concurrentRaceExecuted,
            concurrentRaceConverged,
            cleanupValidated,
            syntheticPersistenceRetained,
            passed,
            failureCode,
            failureMessage);
    }

    private async Task<bool> CleanupAndVerifyAsync(
        Guid targetOrganizationId,
        string rollbackAuthority,
        string concurrentAuthority,
        CancellationToken cancellationToken)
    {
        var authorities =
            new[]
            {
                rollbackAuthority,
                concurrentAuthority
            };

        await using var db =
            await _resolver
                .CreateForTrustedMaintenanceAsync(
                    targetOrganizationId,
                    cancellationToken);

        /*
         * Capture only canonical users reached through the exact
         * validation source-authority keys before removing bindings.
         * User ingestion never cross-matches users across sources, so
         * these canonical IDs are fixture-owned.
         */
        var fixtureBindings =
            await db
                .Set<ComplianceSourceBinding>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey))
                .ToArrayAsync(
                    cancellationToken);

        var canonicalUserIds =
            fixtureBindings
                .Where(
                    value =>
                        string.Equals(
                            value.ObjectKind,
                            ComplianceOperationsSourceObjectKinds.User,
                            StringComparison.Ordinal) &&
                        value.CanonicalObjectId.HasValue)
                .Select(
                    value =>
                        value.CanonicalObjectId!.Value)
                .Distinct()
                .ToArray();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            await db
                .Set<ComplianceSourceObservation>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey))
                .ExecuteDeleteAsync(
                    cancellationToken);

            await db
                .Set<ComplianceSourceHealth>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey))
                .ExecuteDeleteAsync(
                    cancellationToken);

            await db
                .Set<ComplianceSourceSyncCursor>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey))
                .ExecuteDeleteAsync(
                    cancellationToken);

            await db
                .Set<ComplianceSourceSyncRun>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey))
                .ExecuteDeleteAsync(
                    cancellationToken);

            await db
                .Set<ComplianceSourceBinding>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey))
                .ExecuteDeleteAsync(
                    cancellationToken);

            if (canonicalUserIds.Length > 0)
            {
                await db
                    .Set<ComplianceUserLicense>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            canonicalUserIds.Contains(
                                value.ComplianceUserId))
                    .ExecuteDeleteAsync(
                        cancellationToken);

                await db
                    .Set<ComplianceUserClassificationHistory>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            canonicalUserIds.Contains(
                                value.ComplianceUserId))
                    .ExecuteDeleteAsync(
                        cancellationToken);

                await db
                    .Set<ComplianceServiceAccountProfile>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            canonicalUserIds.Contains(
                                value.ComplianceUserId))
                    .ExecuteDeleteAsync(
                        cancellationToken);

                await db
                    .Set<ComplianceUser>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            canonicalUserIds.Contains(
                                value.Id))
                    .ExecuteDeleteAsync(
                        cancellationToken);
            }

            await transaction.CommitAsync(
                cancellationToken);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }
            catch
            {
                /*
                 * Preserve the cleanup failure.
                 */
            }

            throw;
        }

        db.ChangeTracker.Clear();

        var retainedSourceRows =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey),
                    cancellationToken) +
            await db
                .Set<ComplianceSourceObservation>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey),
                    cancellationToken) +
            await db
                .Set<ComplianceSourceHealth>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey),
                    cancellationToken) +
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey),
                    cancellationToken) +
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorities.Contains(
                            value.SourceAuthorityKey),
                    cancellationToken);

        var retainedCanonicalUsers =
            canonicalUserIds.Length == 0
                ? 0
                : await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            canonicalUserIds.Contains(
                                value.Id),
                        cancellationToken);

        return
            retainedSourceRows == 0 &&
            retainedCanonicalUsers == 0;
    }

    private static Task<int> CountFixtureSourceRowsAsync(
        TenantDbContext db,
        string sourceAuthorityKey,
        CancellationToken cancellationToken)
    {
        return CountAsync();

        async Task<int> CountAsync()
        {
            return
                await db
                    .Set<ComplianceSourceBinding>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey,
                        cancellationToken) +
                await db
                    .Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey,
                        cancellationToken) +
                await db
                    .Set<ComplianceSourceHealth>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey,
                        cancellationToken) +
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey,
                        cancellationToken) +
                await db
                    .Set<ComplianceSourceSyncCursor>()
                    .AsNoTracking()
                    .CountAsync(
                        value =>
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey,
                        cancellationToken);
        }
    }

    private static string SerializeUserPayload(
        string displayName)
    {
        return JsonSerializer.Serialize(
            new ComplianceUserObservationPayload
            {
                DisplayName =
                    displayName,

                UserPrincipalName =
                    $"{Guid.NewGuid():N}@step240df3.invalid",

                UserType =
                    "Member",

                Status =
                    "Enabled"
            });
    }

    private static void Require(
        bool condition,
        string code,
        string message)
    {
        if (!condition)
        {
            throw new
                ComplianceOperationsInventoryIngestionLiveValidationException(
                    code,
                    message);
        }
    }

    private sealed class
        ComplianceOperationsInventoryIngestionLiveValidationException
        : Exception
    {
        public
            ComplianceOperationsInventoryIngestionLiveValidationException(
                string code,
                string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}