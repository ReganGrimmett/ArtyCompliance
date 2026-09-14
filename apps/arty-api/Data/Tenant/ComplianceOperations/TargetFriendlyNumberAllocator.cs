using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class TargetFriendlyNumberAllocator
{
    private const string AllocationSql =
        """
        INSERT INTO target_friendly_number_sequences ("Prefix", "NextValue")
        VALUES (@prefix, 1)
        ON CONFLICT ("Prefix")
        DO UPDATE SET "NextValue" =
            target_friendly_number_sequences."NextValue" + 1
        RETURNING "NextValue";
        """;

    public static async Task<string> AllocateAsync(
        TenantDbContext db,
        string prefix,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (!TargetFriendlyNumberPrefixes.All.Contains(prefix))
        {
            throw new InvalidOperationException(
                $"Unsupported target friendly-number prefix '{prefix}'.");
        }

        var connection =
            db.Database.GetDbConnection();

        var openedHere =
            connection.State !=
                ConnectionState.Open;

        if (openedHere)
        {
            await db.Database.OpenConnectionAsync(
                cancellationToken);
        }

        try
        {
            await using var command =
                connection.CreateCommand();

            command.CommandText =
                AllocationSql;

            if (db.Database.CurrentTransaction is not null)
            {
                command.Transaction =
                    db.Database.CurrentTransaction
                        .GetDbTransaction();
            }

            var parameter =
                command.CreateParameter();

            parameter.ParameterName =
                "@prefix";

            parameter.Value =
                prefix;

            command.Parameters.Add(
                parameter);

            var scalar =
                await command.ExecuteScalarAsync(
                    cancellationToken);

            if (
                scalar is null ||
                scalar is DBNull)
            {
                throw new InvalidOperationException(
                    "The target friendly-number allocator did not return a sequence value.");
            }

            var value =
                Convert.ToInt64(
                    scalar,
                    CultureInfo.InvariantCulture);

            return Format(
                prefix,
                value);
        }
        finally
        {
            if (openedHere)
            {
                await db.Database.CloseConnectionAsync();
            }
        }
    }

    public static string Format(
        string prefix,
        long value)
    {
        if (!TargetFriendlyNumberPrefixes.All.Contains(prefix))
        {
            throw new ArgumentOutOfRangeException(
                nameof(prefix),
                prefix,
                "Unsupported target friendly-number prefix.");
        }

        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                value,
                "Friendly-number values must be positive.");
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{prefix}-{value:D6}");
    }
}