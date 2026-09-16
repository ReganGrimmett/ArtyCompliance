using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewPostgreSqlTests
{
    private const string
        RequireEnvironmentVariable =
            "ARTY_REQUIRE_POSTGRES_REGRESSION";

    /*
     * Reuse the established Compliance Operations PostgreSQL
     * regression connection contract. The value is an administrative
     * PostgreSQL connection capable of CREATE/DROP DATABASE.
     */
    private const string
        ConnectionEnvironmentVariable =
            "ARTY_STEP240EB2C3_POSTGRES";

    [Fact]
    public async Task
        PostgreSql_concurrent_materializers_converge_to_one_scheduled_review_occurrence()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequireBaseConnection();

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        var targetOrganizationId =
            Guid.NewGuid();

        var occurrence =
            new DateTime(
                2026,
                9,
                16,
                13,
                0,
                0,
                DateTimeKind.Utc);

        Guid cursorId;

        await using (
            var setupDb =
                CreateTenantDb(
                    database.ConnectionString))
        {
            await setupDb.Database
                .MigrateAsync();

            setupDb.Set<ComplianceUser>()
                .Add(
                    User(
                        targetOrganizationId));

            cursorId =
                SeedSchedule(
                    setupDb,
                    targetOrganizationId,
                    occurrence);

            await setupDb.SaveChangesAsync();
        }

        await using var tenantDbA =
            CreateTenantDb(
                database.ConnectionString);

        await using var tenantDbB =
            CreateTenantDb(
                database.ConnectionString);

        var materializerA =
            new ComplianceOperationsScheduledReviewMaterializationService();

        var materializerB =
            new ComplianceOperationsScheduledReviewMaterializationService();

        await Task.WhenAll(
            materializerA.ProcessDueAsync(
                tenantDbA,
                targetOrganizationId,
                occurrence,
                maximumOccurrences:
                    1),
            materializerB.ProcessDueAsync(
                tenantDbB,
                targetOrganizationId,
                occurrence,
                maximumOccurrences:
                    1));

        await using var verificationDb =
            CreateTenantDb(
                database.ConnectionString);

        var review =
            Assert.Single(
                await verificationDb
                    .Set<ComplianceScheduledReview>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            "SR-000001",
            review.FriendlyNumber);

        Assert.Equal(
            occurrence,
            review.ScheduledForUtc);

        Assert.Equal(
            ComplianceScheduledReviewScopeKeys.Users,
            review.ScopeKey);

        var item =
            Assert.Single(
                await verificationDb
                    .Set<ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            review.Id,
            item.ScheduledReviewId);

        Assert.Equal(
            ComplianceScheduledReviewSubjectKinds.User,
            item.SubjectKind);

        Assert.Equal(
            ComplianceOperationsScheduledReviewItemDispositions
                .Pending,
            item.Disposition);

        Assert.Single(
            await verificationDb
                .Set<ComplianceScheduledReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.EventType ==
                        ComplianceOperationsScheduledReviewEventTypes
                            .Generated)
                .ToArrayAsync());

        var cursor =
            await verificationDb
                .Set<
                    ComplianceScheduledReviewScheduleCursor>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            cursorId);

        Assert.Equal(
            occurrence,
            cursor.LastMaterializedOccurrenceAtUtc);

        Assert.Equal(
            occurrence.AddDays(7),
            cursor.NextOccurrenceAtUtc);

        /*
         * A post-convergence replay at the same clock position cannot
         * generate another occurrence.
         */
        var replay =
            await new
                ComplianceOperationsScheduledReviewMaterializationService()
                .ProcessDueAsync(
                    verificationDb,
                    targetOrganizationId,
                    occurrence,
                    maximumOccurrences:
                        1);

        Assert.Equal(
            0,
            replay.Materialized);

        Assert.Single(
            await verificationDb
                .Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        PostgreSql_generated_event_failure_rolls_back_run_item_cursor_and_friendly_number()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequireBaseConnection();

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        var targetOrganizationId =
            Guid.NewGuid();

        var occurrence =
            new DateTime(
                2026,
                9,
                16,
                14,
                0,
                0,
                DateTimeKind.Utc);

        Guid cursorId;

        await using (
            var setupDb =
                CreateTenantDb(
                    database.ConnectionString))
        {
            await setupDb.Database
                .MigrateAsync();

            setupDb.Set<ComplianceUser>()
                .Add(
                    User(
                        targetOrganizationId));

            cursorId =
                SeedSchedule(
                    setupDb,
                    targetOrganizationId,
                    occurrence);

            await setupDb.SaveChangesAsync();

            await setupDb.Database
                .ExecuteSqlRawAsync(
                    """
                    CREATE FUNCTION step240fcc2_fail_generated_event()
                    RETURNS trigger
                    LANGUAGE plpgsql
                    AS $function$
                    BEGIN
                        RAISE EXCEPTION
                            'STEP240FCC2_FORCED_GENERATED_EVENT_FAILURE';
                    END;
                    $function$;
                    """);

            await setupDb.Database
                .ExecuteSqlRawAsync(
                    """
                    CREATE TRIGGER step240fcc2_fail_generated_event_trigger
                    BEFORE INSERT
                    ON compliance_scheduled_review_events
                    FOR EACH ROW
                    WHEN (NEW."EventType" = 'Generated')
                    EXECUTE FUNCTION
                        step240fcc2_fail_generated_event();
                    """);
        }

        /*
         * Use a dedicated context for the failing transaction.
         * Its tracked Added entities are discarded with the context
         * after the database transaction rolls back.
         */
        await using (
            var failingDb =
                CreateTenantDb(
                    database.ConnectionString))
        {
            var materializer =
                new ComplianceOperationsScheduledReviewMaterializationService();

            _ =
                await Assert.ThrowsAnyAsync<Exception>(
                    () =>
                        materializer.ProcessDueAsync(
                            failingDb,
                            targetOrganizationId,
                            occurrence,
                            maximumOccurrences:
                                1));
        }

        await using (
            var rollbackVerificationDb =
                CreateTenantDb(
                    database.ConnectionString))
        {
            Assert.Empty(
                await rollbackVerificationDb
                    .Set<ComplianceScheduledReview>()
                    .AsNoTracking()
                    .ToArrayAsync());

            Assert.Empty(
                await rollbackVerificationDb
                    .Set<ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .ToArrayAsync());

            Assert.Empty(
                await rollbackVerificationDb
                    .Set<ComplianceScheduledReviewEvent>()
                    .AsNoTracking()
                    .ToArrayAsync());

            var cursor =
                await rollbackVerificationDb
                    .Set<
                        ComplianceScheduledReviewScheduleCursor>()
                    .AsNoTracking()
                    .SingleAsync(
                        value =>
                            value.Id ==
                                cursorId);

            Assert.Null(
                cursor.LastMaterializedOccurrenceAtUtc);

            Assert.Equal(
                occurrence,
                cursor.NextOccurrenceAtUtc);

            var sequenceCount =
                await rollbackVerificationDb.Database
                    .SqlQueryRaw<int>(
                        """
                        SELECT COUNT(*)::integer AS "Value"
                        FROM target_friendly_number_sequences
                        WHERE "Prefix" = 'SR'
                        """)
                    .SingleAsync();

            Assert.Equal(
                0,
                sequenceCount);

            await rollbackVerificationDb.Database
                .ExecuteSqlRawAsync(
                    """
                    DROP TRIGGER
                    IF EXISTS step240fcc2_fail_generated_event_trigger
                    ON compliance_scheduled_review_events;
                    """);

            await rollbackVerificationDb.Database
                .ExecuteSqlRawAsync(
                    """
                    DROP FUNCTION
                    IF EXISTS step240fcc2_fail_generated_event();
                    """);
        }

        /*
         * Retry after removing the injected database failure.
         * SR-000001 proves the allocator participated in the rolled
         * back transaction instead of leaking a consumed sequence.
         */
        await using (
            var retryDb =
                CreateTenantDb(
                    database.ConnectionString))
        {
            var materializer =
                new ComplianceOperationsScheduledReviewMaterializationService();

            var result =
                await materializer
                    .ProcessDueAsync(
                        retryDb,
                        targetOrganizationId,
                        occurrence,
                        maximumOccurrences:
                            1);

            Assert.Equal(
                1,
                result.Materialized);
        }

        await using var finalVerificationDb =
            CreateTenantDb(
                database.ConnectionString);

        var review =
            Assert.Single(
                await finalVerificationDb
                    .Set<ComplianceScheduledReview>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            "SR-000001",
            review.FriendlyNumber);

        Assert.Single(
            await finalVerificationDb
                .Set<ComplianceScheduledReviewItem>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Single(
            await finalVerificationDb
                .Set<ComplianceScheduledReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.EventType ==
                        ComplianceOperationsScheduledReviewEventTypes
                            .Generated)
                .ToArrayAsync());

        var finalCursor =
            await finalVerificationDb
                .Set<
                    ComplianceScheduledReviewScheduleCursor>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            cursorId);

        Assert.Equal(
            occurrence,
            finalCursor.LastMaterializedOccurrenceAtUtc);

        Assert.Equal(
            occurrence.AddDays(7),
            finalCursor.NextOccurrenceAtUtc);
    }

    private static bool PostgreSqlRegressionIsRequired() =>
        string.Equals(
            Environment.GetEnvironmentVariable(
                RequireEnvironmentVariable),
            "1",
            StringComparison.Ordinal);

    private static string RequireBaseConnection()
    {
        var value =
            Environment.GetEnvironmentVariable(
                ConnectionEnvironmentVariable);

        Assert.False(
            string.IsNullOrWhiteSpace(
                value),
            $"{ConnectionEnvironmentVariable} is required when PostgreSQL regression validation is enabled.");

        return value!;
    }

    private static ComplianceUser User(
        Guid targetOrganizationId) =>
        new()
        {
            TargetOrganizationId =
                targetOrganizationId,

            DisplayName =
                "Step 240FC PostgreSQL User",

            UserPrincipalName =
                "step240fc@example.invalid",

            Email =
                "step240fc@example.invalid",

            UserType =
                "Member",

            Status =
                "Enabled",

            ClassificationKey =
                "Unclassified",

            Version =
                1,

            ConcurrencyToken =
                Guid.NewGuid(),

            CreatedAtUtc =
                DateTime.UtcNow,

            UpdatedAtUtc =
                DateTime.UtcNow
        };

    private static Guid SeedSchedule(
        TenantDbContext db,
        Guid targetOrganizationId,
        DateTime occurrence)
    {
        var scheduleId =
            Guid.NewGuid();

        var scheduleVersion =
            new ComplianceScheduledReviewScheduleVersion
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    targetOrganizationId,

                ReviewScheduleId =
                    scheduleId,

                SourceSettingsVersion =
                    1,

                VersionNumber =
                    1,

                DefinitionFingerprint =
                    new string(
                        'a',
                        64),

                Name =
                    "Step 240FC PostgreSQL Review",

                ScopeKey =
                    ComplianceScheduledReviewScopeKeys
                        .Users,

                ResponsibilityArea =
                    ComplianceScheduledReviewScopeKeys
                        .Users,

                RecurrenceRule =
                    "FREQ=WEEKLY",

                RecurrenceAnchorUtc =
                    occurrence,

                TimeZoneId =
                    "UTC",

                DueAfterDays =
                    7,

                ScopeFilterJson =
                    "{}",

                IsEnabled =
                    true,

                DefinitionJson =
                    "{}",

                CreatedAtUtc =
                    occurrence
            };

        var cursor =
            new ComplianceScheduledReviewScheduleCursor
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    targetOrganizationId,

                ReviewScheduleId =
                    scheduleId,

                CurrentScheduleVersionId =
                    scheduleVersion.Id,

                NextOccurrenceAtUtc =
                    occurrence,

                LastMaterializedOccurrenceAtUtc =
                    null,

                LastEvaluatedAtUtc =
                    null,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    occurrence,

                UpdatedAtUtc =
                    occurrence
            };

        db.Set<
                ComplianceScheduledReviewScheduleVersion>()
            .Add(
                scheduleVersion);

        db.Set<
                ComplianceScheduledReviewScheduleCursor>()
            .Add(
                cursor);

        return cursor.Id;
    }

    private static TenantDbContext CreateTenantDb(
        string connectionString)
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class TemporaryPostgreSqlDatabase
        : IAsyncDisposable
    {
        private readonly string
            _adminConnectionString;

        private readonly string
            _databaseName;

        private bool
            _disposed;

        private TemporaryPostgreSqlDatabase(
            string adminConnectionString,
            string databaseName,
            string connectionString)
        {
            _adminConnectionString =
                adminConnectionString;

            _databaseName =
                databaseName;

            ConnectionString =
                connectionString;
        }

        public string ConnectionString { get; }

        public static async Task<
            TemporaryPostgreSqlDatabase>
            CreateAsync(
                string baseConnectionString)
        {
            var databaseName =
                "arty_step240fcc2_" +
                Guid.NewGuid()
                    .ToString("N");

            var adminBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        "postgres",

                    Pooling =
                        false
                };

            var tenantBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        databaseName
                };

            await using (
                var connection =
                    new NpgsqlConnection(
                        adminBuilder.ConnectionString))
            {
                await connection.OpenAsync();

                await using var command =
                    connection.CreateCommand();

                command.CommandText =
                    $"""
                    CREATE DATABASE "{databaseName}";
                    """;

                await command.ExecuteNonQueryAsync();
            }

            return new(
                adminBuilder.ConnectionString,
                databaseName,
                tenantBuilder.ConnectionString);
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed =
                true;

            NpgsqlConnection.ClearAllPools();

            await using var connection =
                new NpgsqlConnection(
                    _adminConnectionString);

            await connection.OpenAsync();

            await using var command =
                connection.CreateCommand();

            command.CommandText =
                $"""
                DROP DATABASE
                IF EXISTS "{_databaseName}"
                WITH (FORCE);
                """;

            await command.ExecuteNonQueryAsync();
        }
    }
}