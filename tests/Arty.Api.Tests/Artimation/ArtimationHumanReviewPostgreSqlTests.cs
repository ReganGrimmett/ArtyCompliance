using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationHumanReviewPostgreSqlTests
{
    private const string RequireEnvironmentVariable =
        "ARTY_REQUIRE_POSTGRES_REGRESSION";

    private const string ConnectionEnvironmentVariable =
        "ARTY_STEP240EB2C3_POSTGRES";

    private const string HumanReviewMigrationId =
        "20261002194810_Step241D5HumanReviewHistory";

    [Fact]
    public async Task PostgreSql_migration_enforces_human_review_constraints()
    {
        if (!PostgreSqlRegressionRequired())
            return;

        var baseConnection = RequireBaseConnectionString();

        await using var database =
            await TemporaryPostgreSqlDatabase.CreateAsync(
                baseConnection);

        await using (var db = CreateTenantDb(database.ConnectionString))
            await db.Database.MigrateAsync();

        await using var connection =
            new NpgsqlConnection(database.ConnectionString);

        await connection.OpenAsync();

        Assert.Equal(
            1L,
            await ScalarInt64Async(
                connection,
                """
                SELECT COUNT(*)
                FROM "__EFMigrationsHistory"
                WHERE "MigrationId" = @migrationId;
                """,
                ("migrationId", HumanReviewMigrationId)));

        Assert.True(
            await ScalarBoolAsync(
                connection,
                """
                SELECT to_regclass('public.artimation_human_review_requests') IS NOT NULL;
                """));

        Assert.True(
            await ScalarBoolAsync(
                connection,
                """
                SELECT to_regclass('public.artimation_human_review_decisions') IS NOT NULL;
                """));

        var requestIndexes =
            await ReadStringsAsync(
                connection,
                """
                SELECT indexdef
                FROM pg_indexes
                WHERE schemaname = 'public'
                  AND tablename = 'artimation_human_review_requests';
                """);

        Assert.Contains(
            requestIndexes,
            value =>
                value.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) &&
                value.Contains("\"JobId\", \"FrameFingerprint\"", StringComparison.Ordinal));

        var decisionIndexes =
            await ReadStringsAsync(
                connection,
                """
                SELECT indexdef
                FROM pg_indexes
                WHERE schemaname = 'public'
                  AND tablename = 'artimation_human_review_decisions';
                """);

        Assert.Contains(
            decisionIndexes,
            value =>
                value.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) &&
                value.Contains("(\"RequestId\")", StringComparison.Ordinal));

        Assert.Contains(
            decisionIndexes,
            value =>
                value.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) &&
                value.Contains(
                    "\"TargetOrganizationId\", \"IdempotencyKey\"",
                    StringComparison.Ordinal));

        var foreignKeys =
            await ReadStringsAsync(
                connection,
                """
                SELECT c.contype::text || ':' || c.confdeltype::text || ':' || pg_get_constraintdef(c.oid)
                FROM pg_constraint AS c
                INNER JOIN pg_class AS t
                    ON t.oid = c.conrelid
                INNER JOIN pg_namespace AS n
                    ON n.oid = t.relnamespace
                WHERE n.nspname = 'public'
                  AND t.relname IN (
                      'artimation_human_review_requests',
                      'artimation_human_review_decisions')
                  AND c.contype = 'f'
                ORDER BY t.relname, c.conname;
                """);

        Assert.Equal(3, foreignKeys.Count);
        Assert.All(
            foreignKeys,
            value =>
                Assert.StartsWith(
                    "f:r:",
                    value,
                    StringComparison.Ordinal));

        var checks =
            await ReadStringsAsync(
                connection,
                """
                SELECT pg_get_constraintdef(c.oid)
                FROM pg_constraint AS c
                INNER JOIN pg_class AS t
                    ON t.oid = c.conrelid
                INNER JOIN pg_namespace AS n
                    ON n.oid = t.relnamespace
                WHERE n.nspname = 'public'
                  AND t.relname = 'artimation_human_review_decisions'
                  AND c.contype = 'c';
                """);

        Assert.Contains(
            checks,
            value =>
                value.Contains("Decision", StringComparison.Ordinal) &&
                value.Contains("Continue", StringComparison.Ordinal) &&
                value.Contains("Reject", StringComparison.Ordinal) &&
                value.Contains("Cancel", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PostgreSql_suspension_commits_before_capacity_release()
    {
        if (!PostgreSqlRegressionRequired())
            return;

        await using var fixture =
            await Fixture.CreateAsync(
                RequireBaseConnectionString());

        fixture.Capacity.OnRelease =
            async () =>
            {
                await using var verificationDb =
                    fixture.CreateDb();

                Assert.Equal(
                    ArtimationJobStates.ReviewPending,
                    await verificationDb.ArtimationJobs
                        .AsNoTracking()
                        .Where(value => value.Id == fixture.Job.Id)
                        .Select(value => value.State)
                        .SingleAsync());

                Assert.Equal(
                    ArtimationAttemptStates.ReviewPending,
                    await verificationDb.ArtimationJobAttempts
                        .AsNoTracking()
                        .Where(value => value.Id == fixture.Attempt.Id)
                        .Select(value => value.State)
                        .SingleAsync());

                Assert.Single(
                    await verificationDb.ArtimationHumanReviewRequests
                        .AsNoTracking()
                        .Where(value => value.JobId == fixture.Job.Id)
                        .ToArrayAsync());

                Assert.Single(
                    await verificationDb.ArtimationJobTransitions
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.JobId == fixture.Job.Id &&
                                value.ReasonCode == "review.requested")
                        .ToArrayAsync());
            };

        await fixture.SuspendThroughWorkflowAsync();

        Assert.Equal(1, fixture.Capacity.ReleaseCount);
        Assert.Equal(fixture.Attempt.Id, fixture.Capacity.AttemptId);
    }

    [Fact]
    public async Task PostgreSql_continue_is_atomic_durable_and_idempotent()
    {
        if (!PostgreSqlRegressionRequired())
            return;

        await using var fixture =
            await Fixture.CreateAsync(
                RequireBaseConnectionString());

        var request =
            await fixture.SuspendThroughWorkflowAsync();

        var command =
            fixture.Command(
                request,
                ArtimationHumanReviewDecisionKinds.Continue);

        var first =
            await fixture.Runtime.DecideAsync(
                fixture.Db,
                fixture.Target,
                request.Id,
                command);

        var replay =
            await fixture.Runtime.DecideAsync(
                fixture.Db,
                fixture.Target,
                request.Id,
                command);

        Assert.False(first.Replayed);
        Assert.True(replay.Replayed);
        Assert.Equal(first.Decision, replay.Decision);

        await using var verificationDb =
            fixture.CreateDb();

        var job =
            await verificationDb.ArtimationJobs
                .AsNoTracking()
                .SingleAsync(value => value.Id == fixture.Job.Id);

        Assert.Equal(ArtimationJobStates.Queued, job.State);
        Assert.NotNull(job.NextAttemptAtUtc);
        Assert.Null(job.CompletedAtUtc);

        Assert.Equal(
            ArtimationAttemptStates.ReviewPending,
            await verificationDb.ArtimationJobAttempts
                .AsNoTracking()
                .Where(value => value.Id == fixture.Attempt.Id)
                .Select(value => value.State)
                .SingleAsync());

        Assert.Single(
            await verificationDb.ArtimationHumanReviewDecisions
                .AsNoTracking()
                .Where(value => value.RequestId == request.Id)
                .ToArrayAsync());

        Assert.Single(
            await verificationDb.ArtimationJobTransitions
                .AsNoTracking()
                .Where(
                    value =>
                        value.JobId == fixture.Job.Id &&
                        value.ReasonCode == "review.continued")
                .ToArrayAsync());
    }

    [Fact]
    public async Task PostgreSql_decision_failure_rolls_back_job_transition_and_decision()
    {
        if (!PostgreSqlRegressionRequired())
            return;

        await using var fixture =
            await Fixture.CreateAsync(
                RequireBaseConnectionString());

        var request =
            await fixture.SuspendThroughWorkflowAsync();

        await fixture.Db.Database.ExecuteSqlRawAsync(
            """
            CREATE OR REPLACE FUNCTION step241d5eg_fail_review_decision()
            RETURNS trigger AS $$
            BEGIN
                RAISE EXCEPTION 'step241d5eg forced review-decision failure';
            END;
            $$ LANGUAGE plpgsql;
            """);

        await fixture.Db.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER step241d5eg_fail_review_decision_trigger
            BEFORE INSERT ON artimation_human_review_decisions
            FOR EACH ROW
            EXECUTE FUNCTION step241d5eg_fail_review_decision();
            """);

        var error =
            await Assert.ThrowsAsync<ArtimationJobTenantException>(
                () => fixture.Runtime.DecideAsync(
                    fixture.Db,
                    fixture.Target,
                    request.Id,
                    fixture.Command(
                        request,
                        ArtimationHumanReviewDecisionKinds.Continue)));

        Assert.Equal(409, error.StatusCode);
        Assert.Contains(
            "review.decision.persistence_conflict",
            error.Code,
            StringComparison.Ordinal);

        await using var verificationDb =
            fixture.CreateDb();

        Assert.Equal(
            ArtimationJobStates.ReviewPending,
            await verificationDb.ArtimationJobs
                .AsNoTracking()
                .Where(value => value.Id == fixture.Job.Id)
                .Select(value => value.State)
                .SingleAsync());

        Assert.Equal(
            ArtimationAttemptStates.ReviewPending,
            await verificationDb.ArtimationJobAttempts
                .AsNoTracking()
                .Where(value => value.Id == fixture.Attempt.Id)
                .Select(value => value.State)
                .SingleAsync());

        Assert.Single(
            await verificationDb.ArtimationHumanReviewRequests
                .AsNoTracking()
                .Where(value => value.Id == request.Id)
                .ToArrayAsync());

        Assert.Empty(
            await verificationDb.ArtimationHumanReviewDecisions
                .AsNoTracking()
                .Where(value => value.RequestId == request.Id)
                .ToArrayAsync());

        Assert.Empty(
            await verificationDb.ArtimationJobTransitions
                .AsNoTracking()
                .Where(
                    value =>
                        value.JobId == fixture.Job.Id &&
                        value.ReasonCode == "review.continued")
                .ToArrayAsync());
    }

    private static bool PostgreSqlRegressionRequired() =>
        string.Equals(
            Environment.GetEnvironmentVariable(
                RequireEnvironmentVariable),
            "1",
            StringComparison.Ordinal);

    private static string RequireBaseConnectionString()
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                ConnectionEnvironmentVariable);

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            $"{ConnectionEnvironmentVariable} is required when PostgreSQL regression validation is enabled.");

        return connectionString!;
    }

    private static TenantDbContext CreateTenantDb(
        string connectionString)
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        return new TenantDbContext(options);
    }

    private static async Task<long> ScalarInt64Async(
        NpgsqlConnection connection,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText = sql;

        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);

        return Convert.ToInt64(
            await command.ExecuteScalarAsync());
    }

    private static async Task<bool> ScalarBoolAsync(
        NpgsqlConnection connection,
        string sql)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText = sql;

        return Convert.ToBoolean(
            await command.ExecuteScalarAsync());
    }

    private static async Task<IReadOnlyList<string>> ReadStringsAsync(
        NpgsqlConnection connection,
        string sql)
    {
        await using var command =
            connection.CreateCommand();

        command.CommandText = sql;

        await using var reader =
            await command.ExecuteReaderAsync();

        var values =
            new List<string>();

        while (await reader.ReadAsync())
            values.Add(reader.GetString(0));

        return values;
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } =
            new(2026, 10, 3, 1, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() =>
            Now;
    }

    private sealed class TestSecurityContext : ICurrentSecurityContext
    {
        public ActiveSecurityContext? Current { get; set; }

        public Task<ActiveSecurityContext?> GetCurrentAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Current);
    }

    private sealed class TestCapacity : IArtimationReviewCapacityLeaseReleaser
    {
        public int ReleaseCount { get; private set; }
        public Guid AttemptId { get; private set; }
        public Func<Task>? OnRelease { get; set; }

        public async Task<bool> ReleaseAsync(
            Guid runnerInstanceId,
            Guid targetOrganizationId,
            Guid jobId,
            Guid attemptId,
            Guid leaseToken,
            string reason,
            CancellationToken cancellationToken = default)
        {
            if (OnRelease is not null)
                await OnRelease();

            ReleaseCount++;
            AttemptId = attemptId;
            return true;
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required TemporaryPostgreSqlDatabase Database { get; init; }
        public required TenantDbContext Db { get; init; }
        public required Guid Target { get; init; }
        public required Guid UserId { get; init; }
        public required ArtimationJob Job { get; init; }
        public required ArtimationJobAttempt Attempt { get; init; }
        public required TestClock Clock { get; init; }
        public required TestSecurityContext Security { get; init; }
        public required TestCapacity Capacity { get; init; }
        public required ArtimationHumanReviewRuntimeTenantService Runtime { get; init; }
        public required ArtimationWorkflowExecutionTenantService Workflow { get; init; }

        public ArtimationInvocationLease Lease =>
            new(
                Job.Id,
                Attempt.Id,
                Attempt.RunnerInstanceId,
                Attempt.LeaseToken);

        public TenantDbContext CreateDb() =>
            CreateTenantDb(Database.ConnectionString);

        public ArtimationHumanReviewDecisionCommand Command(
            ArtimationHumanReviewRequestSnapshot request,
            string decision) =>
            new(
                request.ConcurrencyToken,
                Job.ConcurrencyToken,
                "review:" + request.Id.ToString("N"),
                decision,
                "Reviewed by an authorized PostgreSQL acceptance operator.");

        public async Task<ArtimationHumanReviewRequestSnapshot>
            SuspendThroughWorkflowAsync()
        {
            for (var index = 0; index < 2; index++)
            {
                var admitted =
                    await Workflow.AdmitNextAsync(
                        Db,
                        Target,
                        Lease);

                var action =
                    Assert.Single(admitted.Actions);

                var completed =
                    await Workflow.CompleteAsync(
                        Db,
                        Target,
                        Lease,
                        new ArtimationNativeActionResult(
                            action.Request.InvocationId,
                            action.Request.InvocationConcurrencyToken,
                            false,
                            "{}",
                            "collection.failed",
                            "synthetic"));

                if (index == 0)
                    Assert.Equal(
                        ArtimationScheduleStates.Ready,
                        completed.Decision.State);

                Clock.Now =
                    Clock.Now.AddSeconds(1);
            }

            Assert.Equal(
                ArtimationJobStates.ReviewPending,
                Job.State);

            return ArtimationHumanReviewRecords.Snapshot(
                await Db.ArtimationHumanReviewRequests
                    .SingleAsync());
        }

        public static async Task<Fixture> CreateAsync(
            string baseConnectionString)
        {
            var database =
                await TemporaryPostgreSqlDatabase.CreateAsync(
                    baseConnectionString);

            try
            {
                var db =
                    CreateTenantDb(
                        database.ConnectionString);

                await db.Database.MigrateAsync();

                var clock =
                    new TestClock();

                var target =
                    Guid.NewGuid();

                var user =
                    Guid.NewGuid();

                var compiled =
                    ArtimationWorkflowCompiler.CompileForPublication(
                        ArtimationWorkflowSchemaVersions.Graph,
                        """
                        {
                          "graphVersion":2,
                          "entryNodeId":"root",
                          "nodes":[
                            {
                              "id":"root",
                              "type":"attempt-group",
                              "attempts":["a","b"],
                              "accept":{
                                "validator":"expression.boolean",
                                "validatorVersion":1,
                                "expression":"outputs.last.result != null"
                              },
                              "onExhausted":"ManualReview"
                            },
                            {"id":"a","type":"action","actionType":"windows.system-info","actionVersion":1},
                            {"id":"b","type":"action","actionType":"windows.system-info","actionVersion":1}
                          ]
                        }
                        """,
                        ArtimationRunnerTypes.Windows,
                        "windows.local");

                var runtimeContext =
                    ArtimationRuntimeContextRules.Pin(
                        compiled.Plan,
                        "{}");

                var planJson =
                    ArtimationFingerprint.CanonicalizeJson(
                        JsonSerializer.Serialize(
                            compiled.Plan,
                            new JsonSerializerOptions(
                                JsonSerializerDefaults.Web)));

                var artifactDefinition =
                    new ArtifactDefinition
                    {
                        Key =
                            "step241d5eg.review." +
                            Guid.NewGuid().ToString("N"),
                        SourceType =
                            "Customer",
                        SourceOrganizationId =
                            target,
                        Status =
                            "Published",
                        CurrentPublishedVersionNumber =
                            1,
                        CreatedAtUtc =
                            clock.Now.UtcDateTime
                    };

                var artifactVersion =
                    new ArtifactDefinitionVersion
                    {
                        ArtifactDefinitionId =
                            artifactDefinition.Id,
                        Definition =
                            artifactDefinition,
                        VersionNumber =
                            1,
                        Name =
                            "STEP241D5EG Human Review Acceptance",
                        ArtifactType =
                            "Evidence",
                        RequirementLevel =
                            "Required",
                        CollectionMethod =
                            "Automated",
                        ExpectedEvidenceMetadataJson =
                            "{}",
                        Fingerprint =
                            new string('7', 64),
                        PublishedByUserId =
                            user,
                        PublishedAtUtc =
                            clock.Now.UtcDateTime
                    };

                var connection =
                    new ArtimationConnection
                    {
                        TargetOrganizationId =
                            target,
                        Key =
                            "review.runtime." +
                            Guid.NewGuid().ToString("N"),
                        ServiceType =
                            "windows.local",
                        Status =
                            ArtimationConnectionStatuses.Active,
                        CurrentPublishedVersionNumber =
                            1,
                        CreatedAtUtc =
                            clock.Now.UtcDateTime
                    };

                var version =
                    new ArtimationConnectionVersion
                    {
                        ArtimationConnectionId =
                            connection.Id,
                        Connection =
                            connection,
                        VersionNumber =
                            1,
                        CloudEnvironment =
                            "Commercial",
                        AuthenticationMode =
                            ArtimationAuthenticationModes.None,
                        ApprovedHostsJson =
                            "[]",
                        ApprovedScopesJson =
                            "[]",
                        ApprovedFileRootsJson =
                            "[]",
                        ApprovedRegistryRootsJson =
                            "[]",
                        Fingerprint =
                            new string('d', 64),
                        PublishedAtUtc =
                            clock.Now.UtcDateTime
                    };

                // A production runtime verifies the exact immutable Connection configuration.
                // Preserve review/rollback assertions rather than bypassing source integrity.
                version.Fingerprint = ArtimationFingerprint.ComputeConnection(connection.ServiceType,
                    ArtimationGovernanceRules.NormalizeConnectionDraft(connection.ServiceType, new(
                        version.CloudEnvironment, version.AuthenticationMode, version.CredentialReference,
                        JsonSerializer.Deserialize<string[]>(version.ApprovedHostsJson)!,
                        JsonSerializer.Deserialize<string[]>(version.ApprovedScopesJson)!,
                        JsonSerializer.Deserialize<string[]>(version.ApprovedFileRootsJson)!,
                        JsonSerializer.Deserialize<string[]>(version.ApprovedRegistryRootsJson)!,
                        version.MetadataJson)));

                var binding =
                    new ArtimationExecutionBinding
                    {
                        ExecutionId =
                            Guid.NewGuid(),
                        CorrelationId =
                            Guid.NewGuid(),
                        RequestedByUserId =
                            user,
                        ActorOrganizationId =
                            target,
                        TargetOrganizationId =
                            target,
                        AccessPath =
                            AccessPath.DirectMember.ToString(),
                        ArtifactDefinitionId =
                            artifactDefinition.Id,
                        ArtifactDefinitionVersionId =
                            artifactVersion.Id,
                        ArtifactDefinitionFingerprint =
                            artifactVersion.Fingerprint,
                        ArtifactMappingFingerprint =
                            new string('b', 64),
                        ArtimationDefinitionId =
                            Guid.NewGuid(),
                        ArtimationVersionId =
                            Guid.NewGuid(),
                        RecipeSourceType =
                            ArtimationRecipeSourceTypes.Organization,
                        RecipeOwnerOrganizationId =
                            target,
                        RecipeFingerprint =
                            new string('c', 64),
                        ExecutablePlanSchemaVersion =
                            compiled.Plan.PlanSchemaVersion,
                        ExecutablePlanJson =
                            planJson,
                        ExecutablePlanFingerprint =
                            compiled.Plan.Fingerprint,
                        WorkflowCompatibilityMode =
                            compiled.Plan.CompatibilityMode,
                        RunnerType =
                            ArtimationRunnerTypes.Windows,
                        ServiceType =
                            "windows.local",
                        ConnectionId =
                            connection.Id,
                        ConnectionVersionId =
                            version.Id,
                        ConnectionFingerprint =
                            version.Fingerprint,
                        CloudEnvironment =
                            version.CloudEnvironment,
                        DestinationProfileFingerprint =
                            new string('e', 64),
                        BindingFingerprint =
                            new string('f', 64),
                        AuthorizedAtUtc =
                            clock.Now.UtcDateTime
                    };

                var job =
                    new ArtimationJob
                    {
                        ExecutionBindingId =
                            binding.Id,
                        ExecutionBinding =
                            binding,
                        ExecutionId =
                            binding.ExecutionId,
                        CorrelationId =
                            binding.CorrelationId,
                        TargetOrganizationId =
                            target,
                        IdempotencyKey =
                            "review-runtime:" +
                            Guid.NewGuid().ToString("N"),
                        BindingFingerprint =
                            binding.BindingFingerprint,
                        ExecutablePlanSchemaVersion =
                            compiled.Plan.PlanSchemaVersion,
                        ExecutablePlanJson =
                            planJson,
                        ExecutablePlanFingerprint =
                            compiled.Plan.Fingerprint,
                        WorkflowCompatibilityMode =
                            compiled.Plan.CompatibilityMode,
                        RunnerType =
                            ArtimationRunnerTypes.Windows,
                        CloudEnvironment =
                            binding.CloudEnvironment,
                        State =
                            ArtimationJobStates.Running,
                        MaxAttempts =
                            1,
                        AttemptCount =
                            1,
                        RetryBaseDelaySeconds =
                            5,
                        TimeoutSeconds =
                            600,
                        CreatedAtUtc =
                            clock.Now.UtcDateTime,
                        QueuedAtUtc =
                            clock.Now.UtcDateTime,
                        StartedAtUtc =
                            clock.Now.UtcDateTime,
                        SchedulingContractVersion =
                            runtimeContext.SchedulingContractVersion,
                        SchedulingLimitsJson =
                            runtimeContext.SchedulingLimitsJson,
                        InitialVariablesJson =
                            runtimeContext.InitialVariablesJson,
                        ExecutionContractFingerprint =
                            runtimeContext.ExecutionContractFingerprint,
                        RuntimeContextFingerprint =
                            runtimeContext.RuntimeContextFingerprint
                    };

                var attempt =
                    new ArtimationJobAttempt
                    {
                        JobId =
                            job.Id,
                        Job =
                            job,
                        AttemptNumber =
                            1,
                        RunnerInstanceId =
                            Guid.NewGuid(),
                        RunnerApplicationVersion =
                            "review.postgres.acceptance",
                        RunnerBuildSha256 =
                            new string('8', 64),
                        State =
                            ArtimationAttemptStates.Running,
                        LeaseToken =
                            Guid.NewGuid(),
                        LeaseAcquiredAtUtc =
                            clock.Now.UtcDateTime,
                        LeaseExpiresAtUtc =
                            clock.Now.UtcDateTime.AddMinutes(5),
                        LastHeartbeatAtUtc =
                            clock.Now.UtcDateTime,
                        StartedAtUtc =
                            clock.Now.UtcDateTime
                    };

                db.AddRange(
                    artifactDefinition,
                    artifactVersion,
                    connection,
                    version,
                    binding,
                    job,
                    attempt);

                await db.SaveChangesAsync();

                var security =
                    new TestSecurityContext
                    {
                        Current =
                            new ActiveSecurityContext(
                                user,
                                target,
                                target,
                                null,
                                AccessPath.DirectMember,
                                null,
                                null,
                                new HashSet<string>(
                                    StringComparer.Ordinal)
                                {
                                    ArtyPermissions.Artimation.Runs.View,
                                    ArtyPermissions.Artimation.Runs.Cancel,
                                    ArtyPermissions.Artimation.Collection.Collect,
                                    ArtyPermissions.Artimation.HumanReview.View,
                                    ArtyPermissions.Artimation.HumanReview.Continue,
                                    ArtyPermissions.Artimation.HumanReview.Reject
                                })
                    };

                var capacity =
                    new TestCapacity();

                var review =
                    new ArtimationHumanReviewRuntimeTenantService(
                        security,
                        capacity,
                        clock);

                var journal =
                    new ArtimationInvocationJournalTenantService(
                        clock);

                var workflow =
                    new ArtimationWorkflowExecutionTenantService(
                        journal,
                        clock,
                        review);

                return new Fixture
                {
                    Database =
                        database,
                    Db =
                        db,
                    Target =
                        target,
                    UserId =
                        user,
                    Job =
                        job,
                    Attempt =
                        attempt,
                    Clock =
                        clock,
                    Security =
                        security,
                    Capacity =
                        capacity,
                    Runtime =
                        review,
                    Workflow =
                        workflow
                };
            }
            catch
            {
                await database.DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await Database.DisposeAsync();
        }
    }

    private sealed class TemporaryPostgreSqlDatabase
        : IAsyncDisposable
    {
        private readonly string _adminConnectionString;
        private readonly string _databaseName;
        private bool _disposed;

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

        public static async Task<TemporaryPostgreSqlDatabase> CreateAsync(
            string baseConnectionString)
        {
            var databaseName =
                "arty_step241d5eg_" +
                Guid.NewGuid().ToString("N");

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

            return new TemporaryPostgreSqlDatabase(
                adminBuilder.ConnectionString,
                databaseName,
                tenantBuilder.ConnectionString);
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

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