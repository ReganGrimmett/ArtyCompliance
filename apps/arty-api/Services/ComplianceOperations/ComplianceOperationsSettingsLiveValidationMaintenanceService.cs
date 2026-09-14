using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record ComplianceOperationsSettingsLiveValidationState(
    Guid OrganizationId,
    bool AuthorityResolved,
    bool Step240CMigrationApplied,
    bool Step240CSettingsChangedMigrationApplied,
    bool DefaultReadValidated,
    bool DefaultSaveNoOpValidated,
    bool FirstPersistenceValidated,
    bool PersistenceNoOpValidated,
    bool PostgreSqlJsonbSemanticNoOpValidated,
    bool UpdateValidated,
    bool StaleTokenRejected,
    bool StaleTokenSemanticEqualityRejected,
    bool AuditValidated,
    bool DurableEventValidated,
    bool RollbackValidated,
    bool Passed,
    string? FailureCode,
    string? FailureMessage);

public sealed class
    ComplianceOperationsSettingsLiveValidationMaintenanceService
{
    private const string Step240CMigrationId =
        "20260914191048_Step240CComplianceOperationsSettingsFoundation";

    private const string Step240CSettingsChangedMigrationId =
        "20260914211026_Step240CComplianceSettingsChangedEvent";

    private const string ValidationSectionKey =
        ComplianceOperationsSettingsSectionKeys.InactivityRules;

    private const string ValidationSectionDisplayName =
        "Inactivity Rules";

    private readonly ArtyDbContext _controlPlane;
    private readonly TenantDbContextResolver _resolver;

    public ComplianceOperationsSettingsLiveValidationMaintenanceService(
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
                ComplianceOperationsSettingsLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Trusted maintenance operates only across Organizations
         * that already have canonical authority state.
         *
         * Do not enumerate legacy tenant registrations here and
         * never bootstrap authority as a validation side effect.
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
                ComplianceOperationsSettingsLiveValidationState>(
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
            ComplianceOperationsSettingsLiveValidationState>
        ValidateOneAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var authorityResolved = false;
        var migrationApplied = false;
        var settingsChangedMigrationApplied = false;
        var defaultReadValidated = false;
        var defaultSaveNoOpValidated = false;
        var firstPersistenceValidated = false;
        var persistenceNoOpValidated = false;
        var postgreSqlJsonbSemanticNoOpValidated = false;
        var updateValidated = false;
        var staleTokenRejected = false;
        var staleTokenSemanticEqualityRejected = false;
        var auditValidated = false;
        var durableEventValidated = false;
        var rollbackValidated = false;

        try
        {
            await using var db =
                await _resolver
                    .CreateForTrustedMaintenanceAsync(
                        targetOrganizationId,
                        cancellationToken);

            authorityResolved = true;

            var canConnect =
                await db.Database.CanConnectAsync(
                    cancellationToken);

            Require(
                canConnect,
                "compliance.settings.live.authority_unavailable",
                "The resolved authoritative tenant database could not be reached.");

            var appliedMigrations =
                await db.Database
                    .GetAppliedMigrationsAsync(
                        cancellationToken);

            migrationApplied =
                appliedMigrations.Contains(
                    Step240CMigrationId,
                    StringComparer.Ordinal);

            Require(
                migrationApplied,
                "compliance.settings.live.migration_missing",
                "The Step 240C settings migration is not applied to the resolved authority.");

            settingsChangedMigrationApplied =
                appliedMigrations.Contains(
                    Step240CSettingsChangedMigrationId,
                    StringComparer.Ordinal);

            Require(
                settingsChangedMigrationApplied,
                "compliance.settings.live.changed_event_migration_missing",
                "The Step 240C durable settings-event migration is not applied to the resolved authority.");

            var baselineSectionCount =
                await db
                    .Set<ComplianceOperationsSettingsSection>()
                    .CountAsync(
                        section =>
                            section.TargetOrganizationId ==
                                targetOrganizationId &&
                            section.SectionKey ==
                                ValidationSectionKey,
                        cancellationToken);

            /*
             * The default-read and first-persistence contracts require
             * an unpersisted section. This maintenance command is
             * deliberately fail-closed rather than overwriting an
             * administrator's existing settings.
             */
            Require(
                baselineSectionCount == 0,
                "compliance.settings.live.validation_section_persisted",
                "Inactivity Rules are already persisted. Live first-persistence validation will not overwrite administrator configuration.");

            var baselineTotalSettingsCount =
                await db
                    .Set<ComplianceOperationsSettingsSection>()
                    .CountAsync(
                        cancellationToken);

            var baselineTotalAuditCount =
                await db
                    .Set<ComplianceOperationsSettingsAuditEvent>()
                    .CountAsync(
                        cancellationToken);

            var baselineTotalChangedEventCount =
                await db
                    .Set<ComplianceOperationsSettingsChangedEvent>()
                    .CountAsync(
                        cancellationToken);

            var tenantService =
                new ComplianceOperationsSettingsTenantService(
                    db);

            var defaultJson =
                ComplianceOperationsSettingsDefaults
                    .GetConfigurationJson(
                        ValidationSectionKey);

            var defaultRead =
                await tenantService.GetSectionAsync(
                    targetOrganizationId,
                    ValidationSectionKey,
                    ValidationSectionDisplayName,
                    cancellationToken);

            Require(
                defaultRead.IsDefault &&
                defaultRead.Version == 0 &&
                !defaultRead.ConcurrencyToken.HasValue &&
                string.Equals(
                    defaultRead.Configuration.GetRawText(),
                    defaultJson,
                    StringComparison.Ordinal),
                "compliance.settings.live.default_read_invalid",
                "The unpersisted settings section did not resolve to the canonical default.");

            defaultReadValidated = true;

            var actor =
                new ComplianceOperationsSettingsActor(
                    Guid.NewGuid(),
                    targetOrganizationId,
                    "Direct",
                    "Step240CLiveValidation",
                    null);

            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                /*
                 * 1. Saving the canonical default must remain a no-op:
                 *    no row, no audit, version zero, no token.
                 */
                var defaultSave =
                    await tenantService.SaveSectionAsync(
                        targetOrganizationId,
                        ValidationSectionKey,
                        ValidationSectionDisplayName,
                        defaultJson,
                        expectedConcurrencyToken: null,
                        actor,
                        cancellationToken);

                var rowsAfterDefaultSave =
                    await db
                        .Set<ComplianceOperationsSettingsSection>()
                        .CountAsync(
                            section =>
                                section.TargetOrganizationId ==
                                    targetOrganizationId &&
                                section.SectionKey ==
                                    ValidationSectionKey,
                            cancellationToken);

                var actorAuditAfterDefaultSave =
                    await CountValidationAuditAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                var actorChangedEventsAfterDefaultSave =
                    await CountValidationChangedEventsAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                Require(
                    defaultSave.IsDefault &&
                    defaultSave.Version == 0 &&
                    !defaultSave.ConcurrencyToken.HasValue &&
                    rowsAfterDefaultSave == 0 &&
                    actorAuditAfterDefaultSave == 0 &&
                    actorChangedEventsAfterDefaultSave == 0,
                    "compliance.settings.live.default_save_not_noop",
                    "Saving canonical defaults unexpectedly persisted settings, audit history, or durable settings events.");

                defaultSaveNoOpValidated = true;

                /*
                 * 2. First non-default persistence.
                 *
                 * Values 1/1 are transaction-only validation fixtures,
                 * not product defaults. The transaction is rolled back.
                 */
                var firstJson =
                    NormalizeValidationConfiguration(
                        userInactiveDays: 1,
                        deviceInactiveDays: 1);

                var firstSave =
                    await tenantService.SaveSectionAsync(
                        targetOrganizationId,
                        ValidationSectionKey,
                        ValidationSectionDisplayName,
                        firstJson,
                        expectedConcurrencyToken: null,
                        actor,
                        cancellationToken);

                Require(
                    !firstSave.IsDefault &&
                    firstSave.Version == 1 &&
                    firstSave.ConcurrencyToken.HasValue &&
                    firstSave.ConcurrencyToken.Value != Guid.Empty &&
                    string.Equals(
                        firstSave.Configuration.GetRawText(),
                        firstJson,
                        StringComparison.Ordinal),
                    "compliance.settings.live.first_persistence_invalid",
                    "First non-default settings persistence did not produce version 1 with a concurrency token.");

                var firstToken =
                    firstSave.ConcurrencyToken!.Value;

                var rowsAfterFirstSave =
                    await db
                        .Set<ComplianceOperationsSettingsSection>()
                        .CountAsync(
                            section =>
                                section.TargetOrganizationId ==
                                    targetOrganizationId &&
                                section.SectionKey ==
                                    ValidationSectionKey,
                            cancellationToken);

                Require(
                    rowsAfterFirstSave == 1,
                    "compliance.settings.live.first_persistence_row_invalid",
                    "First settings persistence did not produce exactly one target-owned row.");

                var auditAfterFirstSave =
                    await LoadValidationAuditAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                Require(
                    auditAfterFirstSave.Length == 1 &&
                    auditAfterFirstSave[0].Version == 1 &&
                    string.Equals(
                        auditAfterFirstSave[0].EventType,
                        "compliance.settings.created",
                        StringComparison.Ordinal) &&
                    JsonSemanticallyEquals(auditAfterFirstSave[0].BeforeJson, defaultJson) &&
                    JsonSemanticallyEquals(auditAfterFirstSave[0].AfterJson, firstJson),
                    "compliance.settings.live.created_audit_invalid",
                    "First settings persistence did not append the expected immutable creation audit.");

                var changedEventsAfterFirstSave =
                    await LoadValidationChangedEventsAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                Require(
                    changedEventsAfterFirstSave.Length == 1 &&
                    changedEventsAfterFirstSave[0].EventSchemaVersion == 1 &&
                    changedEventsAfterFirstSave[0].SettingsVersion == 1 &&
                    string.Equals(
                        changedEventsAfterFirstSave[0].EventName,
                        ComplianceOperationsSettingsEventNames.SettingsChanged,
                        StringComparison.Ordinal) &&
                    string.Equals(
                        changedEventsAfterFirstSave[0].ChangeKind,
                        ComplianceOperationsSettingsChangeKinds.Created,
                        StringComparison.Ordinal) &&
                    changedEventsAfterFirstSave[0].TargetOrganizationId ==
                        targetOrganizationId &&
                    changedEventsAfterFirstSave[0].UserId ==
                        actor.UserId &&
                    changedEventsAfterFirstSave[0].ActorOrganizationId ==
                        targetOrganizationId &&
                    string.Equals(
                        changedEventsAfterFirstSave[0].AccessPath,
                        "Direct",
                        StringComparison.Ordinal) &&
                    string.Equals(
                        changedEventsAfterFirstSave[0].Designation,
                        "Step240CLiveValidation",
                        StringComparison.Ordinal) &&
                    !changedEventsAfterFirstSave[0].AccessGrantId.HasValue &&
                    JsonSemanticallyEquals(
                        changedEventsAfterFirstSave[0].BeforeJson,
                        defaultJson) &&
                    JsonSemanticallyEquals(
                        changedEventsAfterFirstSave[0].AfterJson,
                        firstJson),
                    "compliance.settings.live.created_changed_event_invalid",
                    "First settings persistence did not append the expected durable ComplianceSettingsChanged creation event.");

                firstPersistenceValidated = true;

                /*
                 * Simulate another request by clearing tracking before
                 * the no-op save.
                 */
                db.ChangeTracker.Clear();

                var persistedAfterFirstSave =
                    await db
                        .Set<ComplianceOperationsSettingsSection>()
                        .AsNoTracking()
                        .SingleAsync(
                            section =>
                                section.TargetOrganizationId ==
                                    targetOrganizationId &&
                                section.SectionKey ==
                                    ValidationSectionKey,
                            cancellationToken);

                Require(
                    !string.Equals(
                        persistedAfterFirstSave.ConfigurationJson,
                        firstJson,
                        StringComparison.Ordinal),
                    "compliance.settings.live.postgresql_jsonb_text_not_normalized",
                    "PostgreSQL jsonb did not produce a textually distinct persisted representation, so the semantic no-op regression boundary was not exercised.");

                Require(
                    JsonSemanticallyEquals(
                        persistedAfterFirstSave.ConfigurationJson,
                        firstJson),
                    "compliance.settings.live.postgresql_jsonb_semantics_changed",
                    "PostgreSQL jsonb round-trip changed the semantic settings document.");

                var noOpSave =
                    await tenantService.SaveSectionAsync(
                        targetOrganizationId,
                        ValidationSectionKey,
                        ValidationSectionDisplayName,
                        firstJson,
                        firstToken,
                        actor,
                        cancellationToken);

                var auditAfterNoOp =
                    await LoadValidationAuditAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                var changedEventsAfterNoOp =
                    await LoadValidationChangedEventsAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                Require(
                    noOpSave.Version == 1 &&
                    noOpSave.ConcurrencyToken == firstToken &&
                    auditAfterNoOp.Length == 1 &&
                    changedEventsAfterNoOp.Length == 1,
                    "compliance.settings.live.persisted_noop_invalid",
                    "An unchanged persisted save advanced version, token, audit history, or durable settings-event history.");

                persistenceNoOpValidated = true;
                postgreSqlJsonbSemanticNoOpValidated = true;

                /*
                 * 3. Valid optimistic-concurrency update.
                 */
                db.ChangeTracker.Clear();

                var secondJson =
                    NormalizeValidationConfiguration(
                        userInactiveDays: 2,
                        deviceInactiveDays: 1);

                var secondSave =
                    await tenantService.SaveSectionAsync(
                        targetOrganizationId,
                        ValidationSectionKey,
                        ValidationSectionDisplayName,
                        secondJson,
                        firstToken,
                        actor,
                        cancellationToken);

                Require(
                    secondSave.Version == 2 &&
                    secondSave.ConcurrencyToken.HasValue &&
                    secondSave.ConcurrencyToken.Value !=
                        firstToken &&
                    string.Equals(
                        secondSave.Configuration.GetRawText(),
                        secondJson,
                        StringComparison.Ordinal),
                    "compliance.settings.live.update_invalid",
                    "A valid settings update did not advance version and concurrency token.");

                var secondToken =
                    secondSave.ConcurrencyToken!.Value;

                var auditAfterUpdate =
                    await LoadValidationAuditAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                Require(
                    auditAfterUpdate.Length == 2 &&
                    auditAfterUpdate[1].Version == 2 &&
                    string.Equals(
                        auditAfterUpdate[1].EventType,
                        "compliance.settings.updated",
                        StringComparison.Ordinal) &&
                    JsonSemanticallyEquals(auditAfterUpdate[1].BeforeJson, firstJson) &&
                    JsonSemanticallyEquals(auditAfterUpdate[1].AfterJson, secondJson),
                    "compliance.settings.live.updated_audit_invalid",
                    "The settings update did not append the expected version-2 audit event.");

                var changedEventsAfterUpdate =
                    await LoadValidationChangedEventsAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                Require(
                    changedEventsAfterUpdate.Length == 2 &&
                    changedEventsAfterUpdate[1].EventSchemaVersion == 1 &&
                    changedEventsAfterUpdate[1].SettingsVersion == 2 &&
                    string.Equals(
                        changedEventsAfterUpdate[1].EventName,
                        ComplianceOperationsSettingsEventNames.SettingsChanged,
                        StringComparison.Ordinal) &&
                    string.Equals(
                        changedEventsAfterUpdate[1].ChangeKind,
                        ComplianceOperationsSettingsChangeKinds.Updated,
                        StringComparison.Ordinal) &&
                    JsonSemanticallyEquals(
                        changedEventsAfterUpdate[1].BeforeJson,
                        firstJson) &&
                    JsonSemanticallyEquals(
                        changedEventsAfterUpdate[1].AfterJson,
                        secondJson),
                    "compliance.settings.live.updated_changed_event_invalid",
                    "The settings update did not append the expected version-2 durable ComplianceSettingsChanged event.");

                updateValidated = true;

                /*
                 * 4. Stale-token rejection.
                 */
                db.ChangeTracker.Clear();

                var persistedBeforeStaleAttempt =
                    await db
                        .Set<ComplianceOperationsSettingsSection>()
                        .AsNoTracking()
                        .SingleAsync(
                            section =>
                                section.TargetOrganizationId ==
                                    targetOrganizationId &&
                                section.SectionKey ==
                                    ValidationSectionKey,
                            cancellationToken);

                Require(
                    JsonSemanticallyEquals(
                        persistedBeforeStaleAttempt.ConfigurationJson,
                        secondJson),
                    "compliance.settings.live.stale_semantic_precondition_invalid",
                    "The stale-token ordering regression did not begin with a requested document semantically equal to the current persisted settings.");

                try
                {
                    _ =
                        await tenantService.SaveSectionAsync(
                            targetOrganizationId,
                            ValidationSectionKey,
                            ValidationSectionDisplayName,
                            secondJson,
                            firstToken,
                            actor,
                            cancellationToken);

                    throw new
                        ComplianceOperationsSettingsLiveValidationException(
                            "compliance.settings.live.stale_semantic_token_accepted",
                            "A stale concurrency token was unexpectedly accepted when the requested settings were semantically equal to the current persisted settings.");
                }
                catch (
                    ComplianceOperationsSettingsTenantConcurrencyException)
                {
                    staleTokenRejected = true;
                    staleTokenSemanticEqualityRejected = true;
                }

                db.ChangeTracker.Clear();

                var current =
                    await tenantService.GetSectionAsync(
                        targetOrganizationId,
                        ValidationSectionKey,
                        ValidationSectionDisplayName,
                        cancellationToken);

                var auditAfterStaleAttempt =
                    await LoadValidationAuditAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                var changedEventsAfterStaleAttempt =
                    await LoadValidationChangedEventsAsync(
                        db,
                        targetOrganizationId,
                        actor.UserId,
                        cancellationToken);

                Require(
                    staleTokenRejected,
                    "compliance.settings.live.stale_token_not_rejected",
                    "The stale settings concurrency token was not rejected.");

                Require(
                    staleTokenSemanticEqualityRejected,
                    "compliance.settings.live.stale_semantic_token_not_rejected",
                    "Concurrency validation did not reject a stale token before semantic no-op evaluation.");

                Require(
                    current.Version == 2,
                    "compliance.settings.live.stale_token_version_side_effect",
                    "The rejected stale-token write altered the settings version.");

                Require(
                    current.ConcurrencyToken == secondToken,
                    "compliance.settings.live.stale_token_concurrency_side_effect",
                    "The rejected stale-token write altered the concurrency token.");

                Require(
                    JsonSemanticallyEquals(
                        current.Configuration.GetRawText(),
                        secondJson),
                    "compliance.settings.live.stale_token_configuration_side_effect",
                    "The rejected stale-token write altered the settings configuration.");

                Require(
                    auditAfterStaleAttempt.Length == 2,
                    "compliance.settings.live.stale_token_audit_side_effect",
                    "The rejected stale-token write altered settings audit history.");

                Require(
                    changedEventsAfterStaleAttempt.Length == 2,
                    "compliance.settings.live.stale_token_changed_event_side_effect",
                    "The rejected stale-token write altered durable settings-event history.");

                /*
                 * 5. Full audit and durable-event attribution.
                 */
                Require(
                    auditAfterStaleAttempt.All(
                        audit =>
                            audit.TargetOrganizationId ==
                                targetOrganizationId &&
                            audit.UserId ==
                                actor.UserId &&
                            audit.ActorOrganizationId ==
                                targetOrganizationId &&
                            string.Equals(
                                audit.AccessPath,
                                "Direct",
                                StringComparison.Ordinal) &&
                            string.Equals(
                                audit.Designation,
                                "Step240CLiveValidation",
                                StringComparison.Ordinal) &&
                            !audit.AccessGrantId.HasValue),
                    "compliance.settings.live.audit_attribution_invalid",
                    "Live settings audit events did not preserve the complete actor/target context.");

                auditValidated = true;

                Require(
                    changedEventsAfterStaleAttempt.All(
                        changedEvent =>
                            changedEvent.TargetOrganizationId ==
                                targetOrganizationId &&
                            changedEvent.UserId ==
                                actor.UserId &&
                            changedEvent.ActorOrganizationId ==
                                targetOrganizationId &&
                            string.Equals(
                                changedEvent.AccessPath,
                                "Direct",
                                StringComparison.Ordinal) &&
                            string.Equals(
                                changedEvent.Designation,
                                "Step240CLiveValidation",
                                StringComparison.Ordinal) &&
                            !changedEvent.AccessGrantId.HasValue),
                    "compliance.settings.live.changed_event_attribution_invalid",
                    "Durable settings events did not preserve the complete actor/target context.");

                durableEventValidated = true;

                /*
                 * Every validation mutation is intentionally rolled
                 * back. Do not commit synthetic configuration.
                 */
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

            db.ChangeTracker.Clear();

            var finalTotalSettingsCount =
                await db
                    .Set<ComplianceOperationsSettingsSection>()
                    .CountAsync(
                        cancellationToken);

            var finalTotalAuditCount =
                await db
                    .Set<ComplianceOperationsSettingsAuditEvent>()
                    .CountAsync(
                        cancellationToken);

            var finalTotalChangedEventCount =
                await db
                    .Set<ComplianceOperationsSettingsChangedEvent>()
                    .CountAsync(
                        cancellationToken);

            var finalValidationSectionCount =
                await db
                    .Set<ComplianceOperationsSettingsSection>()
                    .CountAsync(
                        section =>
                            section.TargetOrganizationId ==
                                targetOrganizationId &&
                            section.SectionKey ==
                                ValidationSectionKey,
                        cancellationToken);

            var defaultReadAfterRollback =
                await tenantService.GetSectionAsync(
                    targetOrganizationId,
                    ValidationSectionKey,
                    ValidationSectionDisplayName,
                    cancellationToken);

            rollbackValidated =
                finalTotalSettingsCount ==
                    baselineTotalSettingsCount &&
                finalTotalAuditCount ==
                    baselineTotalAuditCount &&
                finalTotalChangedEventCount ==
                    baselineTotalChangedEventCount &&
                finalValidationSectionCount ==
                    baselineSectionCount &&
                defaultReadAfterRollback.IsDefault &&
                defaultReadAfterRollback.Version == 0 &&
                !defaultReadAfterRollback
                    .ConcurrencyToken
                    .HasValue;

            Require(
                rollbackValidated,
                "compliance.settings.live.rollback_invalid",
                "Live settings validation left synthetic settings, audit, or durable settings-event persistence behind.");

            return new(
                targetOrganizationId,
                authorityResolved,
                migrationApplied,
                settingsChangedMigrationApplied,
                defaultReadValidated,
                defaultSaveNoOpValidated,
                firstPersistenceValidated,
                persistenceNoOpValidated,
                postgreSqlJsonbSemanticNoOpValidated,
                updateValidated,
                staleTokenRejected,
                staleTokenSemanticEqualityRejected,
                auditValidated,
                durableEventValidated,
                rollbackValidated,
                true,
                null,
                null);
        }
        catch (
            ComplianceOperationsSettingsLiveValidationException
                exception)
        {
            return new(
                targetOrganizationId,
                authorityResolved,
                migrationApplied,
                settingsChangedMigrationApplied,
                defaultReadValidated,
                defaultSaveNoOpValidated,
                firstPersistenceValidated,
                persistenceNoOpValidated,
                postgreSqlJsonbSemanticNoOpValidated,
                updateValidated,
                staleTokenRejected,
                staleTokenSemanticEqualityRejected,
                auditValidated,
                durableEventValidated,
                rollbackValidated,
                false,
                exception.Code,
                exception.Message);
        }
        catch (Exception exception)
        {
            return new(
                targetOrganizationId,
                authorityResolved,
                migrationApplied,
                settingsChangedMigrationApplied,
                defaultReadValidated,
                defaultSaveNoOpValidated,
                firstPersistenceValidated,
                persistenceNoOpValidated,
                postgreSqlJsonbSemanticNoOpValidated,
                updateValidated,
                staleTokenRejected,
                staleTokenSemanticEqualityRejected,
                auditValidated,
                durableEventValidated,
                rollbackValidated,
                false,
                "compliance.settings.live.unexpected_failure",
                $"{exception.GetType().Name}: {exception.Message}");
        }
    }

    private static string NormalizeValidationConfiguration(
        int userInactiveDays,
        int deviceInactiveDays)
    {
        var configuration =
            JsonSerializer.SerializeToElement(
                new ComplianceInactivityRulesConfiguration
                {
                    UserInactiveDays =
                        userInactiveDays,

                    DeviceInactiveDays =
                        deviceInactiveDays,

                    RequireReview =
                        true,

                    ExcludedCanonicalUserIds =
                        [],

                    ExcludedCanonicalDeviceIds =
                        [],

                    ExcludedAccountReviewRecurrenceRule =
                        null
                },
                ComplianceOperationsSettingsDefaults.JsonOptions);

        return ComplianceOperationsSettingsSchema
            .Normalize(
                ValidationSectionKey,
                configuration)
            .ConfigurationJson;
    }

    private static Task<int> CountValidationAuditAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return db
            .Set<ComplianceOperationsSettingsAuditEvent>()
            .AsNoTracking()
            .CountAsync(
                audit =>
                    audit.TargetOrganizationId ==
                        targetOrganizationId &&
                    audit.SectionKey ==
                        ValidationSectionKey &&
                    audit.UserId ==
                        userId,
                cancellationToken);
    }

    private static Task<
            ComplianceOperationsSettingsAuditEvent[]>
        LoadValidationAuditAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid userId,
            CancellationToken cancellationToken)
    {
        return db
            .Set<ComplianceOperationsSettingsAuditEvent>()
            .AsNoTracking()
            .Where(
                audit =>
                    audit.TargetOrganizationId ==
                        targetOrganizationId &&
                    audit.SectionKey ==
                        ValidationSectionKey &&
                    audit.UserId ==
                        userId)
            .OrderBy(
                audit =>
                    audit.Version)
            .ThenBy(
                audit =>
                    audit.OccurredAtUtc)
            .ToArrayAsync(
                cancellationToken);
    }

        private static Task<int> CountValidationChangedEventsAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return db
            .Set<ComplianceOperationsSettingsChangedEvent>()
            .AsNoTracking()
            .CountAsync(
                changedEvent =>
                    changedEvent.TargetOrganizationId ==
                        targetOrganizationId &&
                    changedEvent.SectionKey ==
                        ValidationSectionKey &&
                    changedEvent.UserId ==
                        userId,
                cancellationToken);
    }

    private static Task<
            ComplianceOperationsSettingsChangedEvent[]>
        LoadValidationChangedEventsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid userId,
            CancellationToken cancellationToken)
    {
        return db
            .Set<ComplianceOperationsSettingsChangedEvent>()
            .AsNoTracking()
            .Where(
                changedEvent =>
                    changedEvent.TargetOrganizationId ==
                        targetOrganizationId &&
                    changedEvent.SectionKey ==
                        ValidationSectionKey &&
                    changedEvent.UserId ==
                        userId)
            .OrderBy(
                changedEvent =>
                    changedEvent.SettingsVersion)
            .ThenBy(
                changedEvent =>
                    changedEvent.OccurredAtUtc)
            .ToArrayAsync(
                cancellationToken);
    }

    private static bool JsonSemanticallyEquals(
        string leftJson,
        string rightJson)
    {
        using var left =
            JsonDocument.Parse(
                leftJson);

        using var right =
            JsonDocument.Parse(
                rightJson);

        return JsonElement.DeepEquals(
            left.RootElement,
            right.RootElement);
    }
private static void Require(
        bool condition,
        string code,
        string message)
    {
        if (!condition)
        {
            throw new
                ComplianceOperationsSettingsLiveValidationException(
                    code,
                    message);
        }
    }

    private sealed class
        ComplianceOperationsSettingsLiveValidationException
        : Exception
    {
        public ComplianceOperationsSettingsLiveValidationException(
            string code,
            string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}