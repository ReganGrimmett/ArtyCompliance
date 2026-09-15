using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Tenant;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceOperationsInventorySchemaLiveValidationState(
        Guid OrganizationId,
        bool AuthorityResolved,
        bool PostgreSqlProvider,
        int MigrationHistoryCount,
        int TablesFound,
        int TablesExpected,
        int UniqueIndexesFound,
        int UniqueIndexesExpected,
        int CheckConstraintsFound,
        int CheckConstraintsExpected,
        int JsonbColumnsFound,
        int JsonbColumnsExpected,
        bool DeviceIdentifierLookupPresent,
        bool DeviceIdentifierLookupUnique,
        bool Passed,
        string? FailureCode,
        string? FailureMessage);

public sealed class
    ComplianceOperationsInventorySchemaLiveValidationMaintenanceService
{
    private const string MigrationId =
        "20260914221437_Step240DComplianceOperationsInventoryFoundation";

    private static readonly string[] ExpectedTables =
    [
        "compliance_users",
        "compliance_user_licenses",
        "compliance_user_classification_history",
        "compliance_groups",
        "compliance_group_memberships",
        "compliance_group_owners",
        "compliance_devices",
        "compliance_device_identifiers",
        "compliance_device_classification_history",
        "compliance_source_bindings",
        "compliance_source_observations",
        "compliance_source_sync_cursors",
        "compliance_source_sync_runs",
        "compliance_source_health",
        "compliance_device_reconciliation_items",
        "compliance_privileged_assignments",
        "compliance_service_account_profiles",
        "compliance_software_products",
        "compliance_software_versions",
        "compliance_software_installations",
        "compliance_sharepoint_access_relationships"
    ];

    private static readonly string[] ExpectedUniqueIndexes =
    [
        "UX_compliance_user_license_source",
        "UX_compliance_group_membership_source",
        "UX_compliance_group_owner_source",
        "UX_compliance_device_identifier_per_device",
        "UX_compliance_device_reconciliation_key",
        "UX_compliance_source_binding_identity",
        "UX_compliance_source_observation_idempotency",
        "UX_compliance_source_sync_cursor_scope",
        "UX_compliance_source_sync_run_idempotency",
        "UX_compliance_source_health_authority",
        "UX_compliance_privileged_assignment_source",
        "UX_compliance_service_account_user",
        "UX_compliance_software_product_key",
        "UX_compliance_software_version_key",
        "UX_compliance_software_installation_source",
        "UX_compliance_sharepoint_access_source"
    ];

    private static readonly string[] ExpectedCheckConstraints =
    [
        "CK_compliance_users_version",
        "CK_compliance_users_classification",
        "CK_compliance_groups_version",
        "CK_compliance_devices_version",
        "CK_compliance_devices_classification",
        "CK_compliance_device_identifier_strength",
        "CK_compliance_device_reconciliation_confidence",
        "CK_compliance_device_reconciliation_status",
        "CK_compliance_device_reconciliation_disposition",
        "CK_compliance_source_binding_version",
        "CK_compliance_source_binding_confidence",
        "CK_compliance_source_binding_state",
        "CK_compliance_source_sync_run_mode",
        "CK_compliance_source_sync_run_status",
        "CK_compliance_source_health_status",
        "CK_compliance_source_health_stale_hours",
        "CK_compliance_source_health_failures",
        "CK_compliance_privileged_assignment_version",
        "CK_compliance_privileged_assignment_state",
        "CK_compliance_privileged_assignment_path",
        "CK_compliance_service_account_detection_status",
        "CK_compliance_software_product_version",
        "CK_compliance_software_product_status",
        "CK_compliance_software_version_version",
        "CK_compliance_software_version_status",
        "CK_compliance_sharepoint_principal_kind",
        "CK_compliance_sharepoint_resource_kind"
    ];

    private static readonly string[] ExpectedJsonbColumns =
    [
        "compliance_source_observations.NormalizedPayloadJson",
        "compliance_source_observations.TechnicalMetadataJson",
        "compliance_device_reconciliation_items.EvidenceJson",
        "compliance_service_account_profiles.CandidateSignalsJson",
        "compliance_service_account_profiles.ExpectedSystemsJson",
        "compliance_sharepoint_access_relationships.PermissionSummaryJson"
    ];

    private const string DeviceIdentifierLookupIndex =
        "IX_compliance_device_identifier_lookup";

    private readonly ArtyDbContext _controlDb;
    private readonly TenantDbContextResolver _tenantResolver;

    public
        ComplianceOperationsInventorySchemaLiveValidationMaintenanceService(
            ArtyDbContext controlDb,
            TenantDbContextResolver tenantResolver)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _tenantResolver =
            tenantResolver ??
            throw new ArgumentNullException(
                nameof(tenantResolver));
    }

    public async Task<
        IReadOnlyList<
            ComplianceOperationsInventorySchemaLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        var organizationIds =
            await _controlDb
                .Set<OrganizationAuthorityState>()
                .AsNoTracking()
                .OrderBy(
                    state =>
                        state.OrganizationId)
                .Select(
                    state =>
                        state.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var results =
            new List<
                ComplianceOperationsInventorySchemaLiveValidationState>(
                    organizationIds.Length);

        foreach (var organizationId in organizationIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using var tenantDb =
                    await _tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            organizationId,
                            cancellationToken);

                results.Add(
                    await ValidateTenantAsync(
                        organizationId,
                        tenantDb,
                        cancellationToken));
            }
            catch (Exception exception)
            {
                results.Add(
                    Failure(
                        organizationId,
                        "compliance.inventory_schema.validation_exception",
                        exception.GetType().Name));
            }
        }

        return results;
    }

    private static async Task<
        ComplianceOperationsInventorySchemaLiveValidationState>
        ValidateTenantAsync(
            Guid organizationId,
            TenantDbContext tenantDb,
            CancellationToken cancellationToken)
    {
        var postgreSqlProvider =
            string.Equals(
                tenantDb.Database.ProviderName,
                "Npgsql.EntityFrameworkCore.PostgreSQL",
                StringComparison.Ordinal);

        if (!postgreSqlProvider)
        {
            return new(
                organizationId,
                true,
                false,
                0,
                0,
                ExpectedTables.Length,
                0,
                ExpectedUniqueIndexes.Length,
                0,
                ExpectedCheckConstraints.Length,
                0,
                ExpectedJsonbColumns.Length,
                false,
                false,
                false,
                "compliance.inventory_schema.provider_invalid",
                "Authoritative tenant provider is not PostgreSQL.");
        }

        await tenantDb.Database.OpenConnectionAsync(
            cancellationToken);

        try
        {
            var connection =
                tenantDb.Database.GetDbConnection();

            var migrations =
                await ReadSingleColumnAsync(
                    connection,
                    """
                    SELECT "MigrationId"
                    FROM "__EFMigrationsHistory";
                    """,
                    cancellationToken);

            var migrationHistoryCount =
                migrations.Count(
                    migration =>
                        string.Equals(
                            migration,
                            MigrationId,
                            StringComparison.Ordinal));

            var tables =
                await ReadSingleColumnAsync(
                    connection,
                    """
                    SELECT table_name
                    FROM information_schema.tables
                    WHERE table_schema = 'public'
                      AND table_type = 'BASE TABLE';
                    """,
                    cancellationToken);

            var tableSet =
                tables.ToHashSet(
                    StringComparer.Ordinal);

            var tablesFound =
                ExpectedTables.Count(
                    tableSet.Contains);

            var indexes =
                await ReadPairsAsync(
                    connection,
                    """
                    SELECT indexname, indexdef
                    FROM pg_indexes
                    WHERE schemaname = 'public';
                    """,
                    cancellationToken);

            var uniqueIndexesFound =
                ExpectedUniqueIndexes.Count(
                    indexName =>
                        indexes.TryGetValue(
                            indexName,
                            out var indexDefinition) &&
                        indexDefinition.Contains(
                            "CREATE UNIQUE INDEX",
                            StringComparison.OrdinalIgnoreCase));

            var deviceIdentifierLookupPresent =
                indexes.TryGetValue(
                    DeviceIdentifierLookupIndex,
                    out var deviceIdentifierLookupDefinition);

            var deviceIdentifierLookupUnique =
                deviceIdentifierLookupPresent &&
                deviceIdentifierLookupDefinition!.Contains(
                    "CREATE UNIQUE INDEX",
                    StringComparison.OrdinalIgnoreCase);

            var constraints =
                await ReadSingleColumnAsync(
                    connection,
                    """
                    SELECT constraint_name
                    FROM information_schema.table_constraints
                    WHERE constraint_schema = 'public'
                      AND constraint_type = 'CHECK';
                    """,
                    cancellationToken);

            var constraintSet =
                constraints.ToHashSet(
                    StringComparer.Ordinal);

            var checkConstraintsFound =
                ExpectedCheckConstraints.Count(
                    constraintSet.Contains);

            var jsonbColumns =
                await ReadJsonbColumnsAsync(
                    connection,
                    cancellationToken);

            var jsonbColumnsFound =
                ExpectedJsonbColumns.Count(
                    jsonbColumns.Contains);

            var passed =
                migrationHistoryCount == 1 &&
                tablesFound == ExpectedTables.Length &&
                uniqueIndexesFound ==
                    ExpectedUniqueIndexes.Length &&
                checkConstraintsFound ==
                    ExpectedCheckConstraints.Length &&
                jsonbColumnsFound ==
                    ExpectedJsonbColumns.Length &&
                deviceIdentifierLookupPresent &&
                !deviceIdentifierLookupUnique;

            string? failureCode = null;
            string? failureMessage = null;

            if (!passed)
            {
                failureCode =
                    "compliance.inventory_schema.contract_mismatch";

                failureMessage =
                    string.Join(
                        ",",
                        new[]
                        {
                            $"migration={migrationHistoryCount}/1",
                            $"tables={tablesFound}/{ExpectedTables.Length}",
                            $"uniqueIndexes={uniqueIndexesFound}/{ExpectedUniqueIndexes.Length}",
                            $"checks={checkConstraintsFound}/{ExpectedCheckConstraints.Length}",
                            $"jsonb={jsonbColumnsFound}/{ExpectedJsonbColumns.Length}",
                            $"lookupPresent={deviceIdentifierLookupPresent}",
                            $"lookupUnique={deviceIdentifierLookupUnique}"
                        });
            }

            return new(
                organizationId,
                true,
                true,
                migrationHistoryCount,
                tablesFound,
                ExpectedTables.Length,
                uniqueIndexesFound,
                ExpectedUniqueIndexes.Length,
                checkConstraintsFound,
                ExpectedCheckConstraints.Length,
                jsonbColumnsFound,
                ExpectedJsonbColumns.Length,
                deviceIdentifierLookupPresent,
                deviceIdentifierLookupUnique,
                passed,
                failureCode,
                failureMessage);
        }
        finally
        {
            await tenantDb.Database.CloseConnectionAsync();
        }
    }

    private static async Task<IReadOnlyList<string>>
        ReadSingleColumnAsync(
            System.Data.Common.DbConnection connection,
            string sql,
            CancellationToken cancellationToken)
    {
        using var command =
            connection.CreateCommand();

        command.CommandText = sql;

        await using var reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        var values =
            new List<string>();

        while (
            await reader.ReadAsync(
                cancellationToken))
        {
            values.Add(
                reader.GetString(0));
        }

        return values;
    }

    private static async Task<
        IReadOnlyDictionary<string, string>>
        ReadPairsAsync(
            System.Data.Common.DbConnection connection,
            string sql,
            CancellationToken cancellationToken)
    {
        using var command =
            connection.CreateCommand();

        command.CommandText = sql;

        await using var reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        var values =
            new Dictionary<string, string>(
                StringComparer.Ordinal);

        while (
            await reader.ReadAsync(
                cancellationToken))
        {
            values[
                reader.GetString(0)] =
                    reader.GetString(1);
        }

        return values;
    }

    private static async Task<HashSet<string>>
        ReadJsonbColumnsAsync(
            System.Data.Common.DbConnection connection,
            CancellationToken cancellationToken)
    {
        using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            SELECT table_name, column_name
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND data_type = 'jsonb';
            """;

        await using var reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        var values =
            new HashSet<string>(
                StringComparer.Ordinal);

        while (
            await reader.ReadAsync(
                cancellationToken))
        {
            values.Add(
                $"{reader.GetString(0)}.{reader.GetString(1)}");
        }

        return values;
    }

    private static
        ComplianceOperationsInventorySchemaLiveValidationState
        Failure(
            Guid organizationId,
            string code,
            string message)
    {
        return new(
            organizationId,
            false,
            false,
            0,
            0,
            ExpectedTables.Length,
            0,
            ExpectedUniqueIndexes.Length,
            0,
            ExpectedCheckConstraints.Length,
            0,
            ExpectedJsonbColumns.Length,
            false,
            false,
            false,
            code,
            message);
    }
}