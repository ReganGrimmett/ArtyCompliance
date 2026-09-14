using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Numerics;
using Arty.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations;

public sealed record TargetFriendlyNumberDuplicateSummary(
    string Identifier,
    long Count);

public sealed record TargetFriendlyNumberDomainPreflight(
    string Prefix,
    string Domain,
    long RecordCount,
    long DuplicateKeyCount,
    string MaximumNumericSuffix,
    bool MaximumFitsInt64,
    IReadOnlyList<TargetFriendlyNumberDuplicateSummary>
        DuplicateSamples);

public sealed record TargetFriendlyNumberTenantPreflight(
    Guid OrganizationId,
    bool AuthorityResolved,
    bool Step240B3Applied,
    bool SequenceTableExists,
    TargetFriendlyNumberDomainPreflight? Tasks,
    TargetFriendlyNumberDomainPreflight? Findings,
    TargetFriendlyNumberDomainPreflight? Poams,
    bool SafeToMigrate,
    string? FailureCode,
    string? FailureMessage);

public sealed class TargetFriendlyNumberPreflightMaintenanceService
{
    public const string MigrationId =
        "20260914161954_Step240B3TargetFriendlyNumberFoundation";

    private readonly ArtyDbContext _controlPlaneDb;
    private readonly TenantDbContextResolver _tenantResolver;

    public TargetFriendlyNumberPreflightMaintenanceService(
        ArtyDbContext controlPlaneDb,
        TenantDbContextResolver tenantResolver)
    {
        _controlPlaneDb =
            controlPlaneDb;

        _tenantResolver =
            tenantResolver;
    }

    public async Task<IReadOnlyList<
        TargetFriendlyNumberTenantPreflight>>
        InspectAllAsync(
            CancellationToken cancellationToken = default)
    {
        /*
         * Enumerate only Organizations that already have canonical
         * authority state. Resolution below still fails closed if
         * authority is missing, unstable, transitioning, not Ready,
         * or otherwise cannot resolve its authoritative database.
         *
         * This maintenance operation must never bootstrap authority.
         */
        var organizationIds =
            await _controlPlaneDb
                .OrganizationAuthorityStates
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.OrganizationId)
                .Select(
                    value =>
                        value.OrganizationId)
                .ToListAsync(
                    cancellationToken);

        var results =
            new List<
                TargetFriendlyNumberTenantPreflight>(
                    organizationIds.Count);

        foreach (var organizationId in organizationIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            results.Add(
                await InspectOneAsync(
                    organizationId,
                    cancellationToken));
        }

        return results;
    }

    private async Task<TargetFriendlyNumberTenantPreflight>
        InspectOneAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        try
        {
            await using var tenantDb =
                await _tenantResolver
                    .CreateForTrustedMaintenanceAsync(
                        organizationId,
                        cancellationToken);

            var connection =
                tenantDb.Database.GetDbConnection();

            var closeConnection =
                connection.State !=
                    ConnectionState.Open;

            if (closeConnection)
            {
                await connection.OpenAsync(
                    cancellationToken);
            }

            try
            {
                var appliedMigrations =
                    await tenantDb.Database
                        .GetAppliedMigrationsAsync(
                            cancellationToken);

                var step240B3Applied =
                    appliedMigrations.Contains(
                        MigrationId,
                        StringComparer.Ordinal);

                var sequenceTableExists =
                    await ExecuteBooleanScalarAsync(
                        connection,
                        """
                        SELECT
                            to_regclass(
                                'public.target_friendly_number_sequences'
                            ) IS NOT NULL;
                        """,
                        cancellationToken);

                var tasks =
                    await InspectDomainAsync(
                        connection,
                        prefix: "T",
                        domain: "Task",
                        table: "assessment_work_items",
                        column: "WorkItemKey",
                        cancellationToken);

                var findings =
                    await InspectDomainAsync(
                        connection,
                        prefix: "F",
                        domain: "Finding",
                        table: "assessment_findings",
                        column: "ReferenceCode",
                        cancellationToken);

                var poams =
                    await InspectDomainAsync(
                        connection,
                        prefix: "P",
                        domain: "POAM",
                        table: "assessment_poam_plans",
                        column: "PlanKey",
                        cancellationToken);

                var safe =
                    !step240B3Applied &&
                    !sequenceTableExists &&
                    tasks.DuplicateKeyCount == 0 &&
                    findings.DuplicateKeyCount == 0 &&
                    poams.DuplicateKeyCount == 0 &&
                    tasks.MaximumFitsInt64 &&
                    findings.MaximumFitsInt64 &&
                    poams.MaximumFitsInt64;

                return new TargetFriendlyNumberTenantPreflight(
                    organizationId,
                    AuthorityResolved: true,
                    Step240B3Applied:
                        step240B3Applied,
                    SequenceTableExists:
                        sequenceTableExists,
                    Tasks:
                        tasks,
                    Findings:
                        findings,
                    Poams:
                        poams,
                    SafeToMigrate:
                        safe,
                    FailureCode:
                        safe
                            ? null
                            : "friendly_number.preflight_unsafe",
                    FailureMessage:
                        safe
                            ? null
                            : BuildUnsafeReason(
                                step240B3Applied,
                                sequenceTableExists,
                                tasks,
                                findings,
                                poams));
            }
            finally
            {
                if (closeConnection)
                {
                    await connection.CloseAsync();
                }
            }
        }
        catch (Exception exception)
        {
            return new TargetFriendlyNumberTenantPreflight(
                organizationId,
                AuthorityResolved: false,
                Step240B3Applied: false,
                SequenceTableExists: false,
                Tasks: null,
                Findings: null,
                Poams: null,
                SafeToMigrate: false,
                FailureCode:
                    "friendly_number.authority_or_database_unavailable",
                FailureMessage:
                    exception.Message);
        }
    }

    private static async Task<
        TargetFriendlyNumberDomainPreflight>
        InspectDomainAsync(
            DbConnection connection,
            string prefix,
            string domain,
            string table,
            string column,
            CancellationToken cancellationToken)
    {
        RequireSqlIdentifier(
            table);

        RequireSqlIdentifier(
            column);

        var recordCount =
            await ExecuteInt64ScalarAsync(
                connection,
                $"""
                SELECT COUNT(*)::bigint
                FROM {table};
                """,
                cancellationToken);

        var duplicateKeyCount =
            await ExecuteInt64ScalarAsync(
                connection,
                $"""
                SELECT COUNT(*)::bigint
                FROM (
                    SELECT "{column}"
                    FROM {table}
                    GROUP BY "{column}"
                    HAVING COUNT(*) > 1
                ) duplicate_keys;
                """,
                cancellationToken);

        var duplicateSamples =
            await ReadDuplicateSamplesAsync(
                connection,
                table,
                column,
                cancellationToken);

        /*
         * Use PostgreSQL numeric rather than bigint while inspecting
         * so an oversized legacy suffix can be reported cleanly
         * instead of causing the preflight itself to overflow.
         */
        var maximumNumericSuffix =
            await ExecuteStringScalarAsync(
                connection,
                $"""
                SELECT COALESCE(
                    MAX(
                        substring(
                            "{column}"
                            from {prefix.Length + 2}
                        )::numeric
                    ),
                    0
                )::text
                FROM {table}
                WHERE "{column}" ~ '^{prefix}-[0-9]+$';
                """,
                cancellationToken);

        var maximumFitsInt64 =
            BigInteger.TryParse(
                maximumNumericSuffix,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var maximum) &&
            maximum >= BigInteger.Zero &&
            maximum < new BigInteger(
                long.MaxValue);

        return new TargetFriendlyNumberDomainPreflight(
            prefix,
            domain,
            recordCount,
            duplicateKeyCount,
            maximumNumericSuffix,
            maximumFitsInt64,
            duplicateSamples);
    }

    private static async Task<
        IReadOnlyList<TargetFriendlyNumberDuplicateSummary>>
        ReadDuplicateSamplesAsync(
            DbConnection connection,
            string table,
            string column,
            CancellationToken cancellationToken)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText =
            $"""
            SELECT
                "{column}",
                COUNT(*)::bigint
            FROM {table}
            GROUP BY "{column}"
            HAVING COUNT(*) > 1
            ORDER BY "{column}"
            LIMIT 20;
            """;

        var results =
            new List<
                TargetFriendlyNumberDuplicateSummary>();

        await using var reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        while (
            await reader.ReadAsync(
                cancellationToken))
        {
            results.Add(
                new TargetFriendlyNumberDuplicateSummary(
                    reader.GetString(0),
                    reader.GetInt64(1)));
        }

        return results;
    }

    private static async Task<long>
        ExecuteInt64ScalarAsync(
            DbConnection connection,
            string sql,
            CancellationToken cancellationToken)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText =
            sql;

        var value =
            await command.ExecuteScalarAsync(
                cancellationToken);

        return Convert.ToInt64(
            value,
            CultureInfo.InvariantCulture);
    }

    private static async Task<bool>
        ExecuteBooleanScalarAsync(
            DbConnection connection,
            string sql,
            CancellationToken cancellationToken)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText =
            sql;

        var value =
            await command.ExecuteScalarAsync(
                cancellationToken);

        return Convert.ToBoolean(
            value,
            CultureInfo.InvariantCulture);
    }

    private static async Task<string>
        ExecuteStringScalarAsync(
            DbConnection connection,
            string sql,
            CancellationToken cancellationToken)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText =
            sql;

        var value =
            await command.ExecuteScalarAsync(
                cancellationToken);

        return Convert.ToString(
                   value,
                   CultureInfo.InvariantCulture)
               ?? "0";
    }

    private static void RequireSqlIdentifier(
        string value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value) ||
            value.Any(
                character =>
                    !(char.IsAsciiLetterOrDigit(
                        character) ||
                      character == '_')))
        {
            throw new InvalidOperationException(
                "Friendly-number maintenance SQL identifier is invalid.");
        }
    }

    private static string BuildUnsafeReason(
        bool step240B3Applied,
        bool sequenceTableExists,
        TargetFriendlyNumberDomainPreflight tasks,
        TargetFriendlyNumberDomainPreflight findings,
        TargetFriendlyNumberDomainPreflight poams)
    {
        var reasons =
            new List<string>();

        if (step240B3Applied)
        {
            reasons.Add(
                "Step240B3 is already recorded as applied");
        }

        if (sequenceTableExists)
        {
            reasons.Add(
                "target_friendly_number_sequences already exists");
        }

        AddDomainUnsafeReasons(
            reasons,
            tasks);

        AddDomainUnsafeReasons(
            reasons,
            findings);

        AddDomainUnsafeReasons(
            reasons,
            poams);

        return string.Join(
            "; ",
            reasons);
    }

    private static void AddDomainUnsafeReasons(
        ICollection<string> reasons,
        TargetFriendlyNumberDomainPreflight domain)
    {
        if (domain.DuplicateKeyCount > 0)
        {
            reasons.Add(
                $"{domain.Domain} has {domain.DuplicateKeyCount} target-global duplicate identifier group(s)");
        }

        if (!domain.MaximumFitsInt64)
        {
            reasons.Add(
                $"{domain.Domain} numeric suffix exceeds the supported Int64 sequence range");
        }
    }
}