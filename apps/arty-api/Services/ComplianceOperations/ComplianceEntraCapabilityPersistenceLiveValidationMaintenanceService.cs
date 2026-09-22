using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record
    ComplianceEntraCapabilityPersistenceLiveValidationState(
        Guid OrganizationId,
        bool AuthorityResolved,
        bool PostgreSqlProvider,
        bool MigrationApplied,
        bool ColumnPresent,
        bool ColumnTypeValid,
        bool ColumnLengthValid,
        bool ColumnNullable,
        bool Passed,
        string? FailureCode,
        string? FailureMessage);

public sealed class
    ComplianceEntraCapabilityPersistenceLiveValidationMaintenanceService
{
    private const string MigrationId =
        "20260921140801_Step240MFR6EntraCapabilityLimitationPersistence";

    private const string TableName =
        "compliance_source_sync_runs";

    private const string ColumnName =
        "CapabilityLimitationCode";

    private readonly ArtyDbContext
        _controlDb;

    private readonly TenantDbContextResolver
        _tenantResolver;

    public
        ComplianceEntraCapabilityPersistenceLiveValidationMaintenanceService(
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
            ComplianceEntraCapabilityPersistenceLiveValidationState>>
        ValidateAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Intentionally uses the same control-plane tenant set as
         * TenantMigrationService: only provisioned tenant databases.
         */
        var organizationIds =
            await _controlDb
                .TenantDatabases
                .AsNoTracking()
                .Where(
                    value =>
                        value.ProvisioningStatus ==
                            TenantProvisioningStatuses
                                .Provisioned)
                .Select(
                    value =>
                        value.OrganizationId)
                .Distinct()
                .OrderBy(
                    value =>
                        value)
                .ToArrayAsync(
                    cancellationToken);

        var results =
            new List<
                ComplianceEntraCapabilityPersistenceLiveValidationState>(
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
                    new(
                        organizationId,
                        AuthorityResolved: false,
                        PostgreSqlProvider: false,
                        MigrationApplied: false,
                        ColumnPresent: false,
                        ColumnTypeValid: false,
                        ColumnLengthValid: false,
                        ColumnNullable: false,
                        Passed: false,
                        FailureCode:
                            "compliance.entra.capability_persistence.validation_exception",
                        FailureMessage:
                            exception.GetType().Name));
            }
        }

        return results;
    }

    private static async Task<
        ComplianceEntraCapabilityPersistenceLiveValidationState>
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
                AuthorityResolved: true,
                PostgreSqlProvider: false,
                MigrationApplied: false,
                ColumnPresent: false,
                ColumnTypeValid: false,
                ColumnLengthValid: false,
                ColumnNullable: false,
                Passed: false,
                FailureCode:
                    "compliance.entra.capability_persistence.provider_invalid",
                FailureMessage:
                    "Authoritative tenant provider is not PostgreSQL.");
        }

        var appliedMigrations =
            await tenantDb.Database
                .GetAppliedMigrationsAsync(
                    cancellationToken);

        var migrationApplied =
            appliedMigrations.Contains(
                MigrationId,
                StringComparer.Ordinal);

        await tenantDb.Database
            .OpenConnectionAsync(
                cancellationToken);

        try
        {
            var metadata =
                await ReadColumnMetadataAsync(
                    tenantDb.Database.GetDbConnection(),
                    cancellationToken);

            var columnPresent =
                metadata is not null;

            var columnTypeValid =
                metadata is not null &&
                string.Equals(
                    metadata.DataType,
                    "character varying",
                    StringComparison.Ordinal);

            var columnLengthValid =
                metadata?.MaximumLength == 250;

            var columnNullable =
                metadata is not null &&
                string.Equals(
                    metadata.IsNullable,
                    "YES",
                    StringComparison.Ordinal);

            var passed =
                migrationApplied &&
                columnPresent &&
                columnTypeValid &&
                columnLengthValid &&
                columnNullable;

            var failureCode =
                passed
                    ? null
                    : !migrationApplied
                        ? "compliance.entra.capability_persistence.migration_missing"
                        : !columnPresent
                            ? "compliance.entra.capability_persistence.column_missing"
                            : !columnTypeValid
                                ? "compliance.entra.capability_persistence.column_type_invalid"
                                : !columnLengthValid
                                    ? "compliance.entra.capability_persistence.column_length_invalid"
                                    : "compliance.entra.capability_persistence.column_nullability_invalid";

            var failureMessage =
                passed
                    ? null
                    : !migrationApplied
                        ? "Capability persistence migration is not applied."
                        : !columnPresent
                            ? "Capability limitation column is not present."
                            : !columnTypeValid
                                ? "Capability limitation column type is invalid."
                                : !columnLengthValid
                                    ? "Capability limitation column length is invalid."
                                    : "Capability limitation column nullability is invalid.";

            return new(
                organizationId,
                AuthorityResolved: true,
                PostgreSqlProvider: true,
                migrationApplied,
                columnPresent,
                columnTypeValid,
                columnLengthValid,
                columnNullable,
                passed,
                failureCode,
                failureMessage);
        }
        finally
        {
            await tenantDb.Database
                .CloseConnectionAsync();
        }
    }

    private static async Task<ColumnMetadata?>
        ReadColumnMetadataAsync(
            DbConnection connection,
            CancellationToken cancellationToken)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            SELECT
                data_type,
                character_maximum_length,
                is_nullable
            FROM information_schema.columns
            WHERE table_schema = current_schema()
              AND table_name = 'compliance_source_sync_runs'
              AND column_name = 'CapabilityLimitationCode';
            """;

        await using var reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        if (
            !await reader.ReadAsync(
                cancellationToken))
        {
            return null;
        }

        var value =
            new ColumnMetadata(
                reader.GetString(0),
                reader.IsDBNull(1)
                    ? null
                    : reader.GetInt32(1),
                reader.GetString(2));

        if (
            await reader.ReadAsync(
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Capability limitation column metadata is ambiguous.");
        }

        return value;
    }

    private sealed record ColumnMetadata(
        string DataType,
        int? MaximumLength,
        string IsNullable);
}