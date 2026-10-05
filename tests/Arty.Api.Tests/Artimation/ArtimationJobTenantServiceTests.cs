using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationJobTenantServiceTests
{
    [Fact]
    public async Task Assessment_scoped_legacy_reads_and_cancellation_cannot_access_another_scope()
    {
        await using var f=await CreateFixtureAsync();var service=new ArtimationJobTenantService();
        var job=await service.CreateAsync(f.Db,f.TargetOrganizationId,f.CreateCommand());var other=Guid.NewGuid();
        Assert.Empty(await service.ListAsync(f.Db,f.TargetOrganizationId,f.Actor,25,assessmentScopeId:other));
        Assert.Single(await service.ListAsync(f.Db,f.TargetOrganizationId,f.Actor,25));
        var read=await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>service.GetAsync(f.Db,f.TargetOrganizationId,job.Id,f.Actor,assessmentScopeId:other));
        Assert.Equal(404,read.StatusCode);
        var cancel=await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>service.CancelAsync(f.Db,f.TargetOrganizationId,
            new(job.Id,job.ConcurrencyToken,f.Actor){AssessmentScopeId=other}));Assert.Equal(404,cancel.StatusCode);
        Assert.Equal(job.ConcurrencyToken,(await service.GetAsync(f.Db,f.TargetOrganizationId,job.Id,f.Actor)).ConcurrencyToken);
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task Assessment_scoped_raw_binding_creation_fails_before_new_job_persistence()
    {
        await using var f=await CreateFixtureAsync();var service=new ArtimationJobTenantService();
        var error=await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>service.CreateAsync(f.Db,f.TargetOrganizationId,
            f.CreateCommand() with{AssessmentScopeId=Guid.NewGuid()}));Assert.Equal(404,error.StatusCode);
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task Job_is_created_queued()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationJobTenantService();

        var job =
            await service.CreateAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                fixture.CreateCommand());

        Assert.Equal(
            ArtimationJobStates.Queued,
            job.State);

        Assert.Equal(0, job.AttemptCount);

        Assert.Single(
            fixture.Db.ArtimationJobTransitions);
    }

    [Fact]
    public async Task Duplicate_idempotent_request_returns_same_job()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationJobTenantService();

        var command =
            fixture.CreateCommand();

        var first =
            await service.CreateAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                command);

        var second =
            await service.CreateAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                command);

        Assert.Equal(
            first.Id,
            second.Id);

        Assert.Equal(
            1,
            await fixture.Db.ArtimationJobs
                .CountAsync());
    }

    [Fact]
    public async Task Same_idempotency_key_with_different_policy_conflicts()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationJobTenantService();

        var command =
            fixture.CreateCommand();

        _ =
            await service.CreateAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                command);

        await Assert.ThrowsAsync<
            ArtimationJobTenantException>(
                () =>
                    service.CreateAsync(
                        fixture.Db,
                        fixture.TargetOrganizationId,
                        command with
                        {
                            TimeoutSeconds =
                                300
                        }));
    }

    [Fact]
    public async Task Job_creation_denies_different_actor_context()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationJobTenantService();

        await Assert.ThrowsAsync<
            ArtimationValidationException>(
                () =>
                    service.CreateAsync(
                        fixture.Db,
                        fixture.TargetOrganizationId,
                        fixture.CreateCommand() with
                        {
                            Actor =
                                new ArtimationActorContext(
                                    Guid.NewGuid(),
                                    Guid.NewGuid(),
                                    fixture
                                        .TargetOrganizationId,
                                    "DirectMember",
                                    null,
                                    null)
                        }));
    }

    [Fact]
    public async Task Job_creation_denies_stale_connection_version()
    {
        await using var fixture =
            await CreateFixtureAsync();

        fixture.Connection
            .CurrentPublishedVersionNumber =
                2;

        await fixture.Db.SaveChangesAsync();

        var service =
            new ArtimationJobTenantService();

        await Assert.ThrowsAsync<
            ArtimationJobTenantException>(
                () =>
                    service.CreateAsync(
                        fixture.Db,
                        fixture.TargetOrganizationId,
                        fixture.CreateCommand()));
    }

    [Fact]
    public async Task Queued_job_cancels_immediately()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationJobTenantService();

        var job =
            await service.CreateAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                fixture.CreateCommand());

        var cancelled =
            await service.CancelAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                new CancelArtimationJobCommand(
                    job.Id,
                    job.ConcurrencyToken,
                    fixture.Actor));

        Assert.Equal(
            ArtimationJobStates.Cancelled,
            cancelled.State);

        Assert.True(
            cancelled.CancellationRequested);
    }

    [Fact]
    public async Task Running_job_sets_cancellation_request_without_rewriting_state()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationJobTenantService();

        var created =
            await service.CreateAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                fixture.CreateCommand());

        var tracked =
            await fixture.Db.ArtimationJobs
                .SingleAsync(
                    value =>
                        value.Id ==
                            created.Id);

        tracked.State =
            ArtimationJobStates.Running;

        tracked.ConcurrencyToken =
            Guid.NewGuid();

        await fixture.Db.SaveChangesAsync();

        var cancelled =
            await service.CancelAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                new CancelArtimationJobCommand(
                    tracked.Id,
                    tracked.ConcurrencyToken,
                    fixture.Actor));

        Assert.Equal(
            ArtimationJobStates.Running,
            cancelled.State);

        Assert.True(
            cancelled.CancellationRequested);
    }

    [Fact]
    public async Task Listing_is_target_scoped()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationJobTenantService();

        _ =
            await service.CreateAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                fixture.CreateCommand());

        var jobs =
            await service.ListAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                fixture.Actor,
                50);

        Assert.Single(jobs);

        Assert.All(
            jobs,
            value =>
                Assert.Equal(
                    fixture.TargetOrganizationId,
                    value.TargetOrganizationId));
    }

    internal static async Task<JobFixture>
        CreateFixtureAsync(
            int maxAttempts = 3)
    {
        var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            Guid.NewGuid();

        var actor =
            new ArtimationActorContext(
                user,
                target,
                target,
                "DirectMember",
                null,
                null);

        var connection =
            new ArtimationConnection
            {
                TargetOrganizationId =
                    target,
                Key =
                    "graph",
                ServiceType =
                    "microsoft.graph",
                Status =
                    ArtimationConnectionStatuses.Active,
                CurrentPublishedVersionNumber =
                    1,
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var connectionVersion =
            new ArtimationConnectionVersion
            {
                ArtimationConnectionId =
                    connection.Id,
                VersionNumber =
                    1,
                CloudEnvironment =
                    "Commercial",
                AuthenticationMode =
                    "ApplicationOAuth",
                CredentialReference =
                    "secretref:keyvault:test",
                ApprovedHostsJson =
                    """["portal.example.com"]""",
                ApprovedScopesJson =
                    "[]",
                ApprovedFileRootsJson =
                    "[]",
                ApprovedRegistryRootsJson =
                    "[]",
                MetadataJson =
                    "{}",
            };

        connectionVersion.Fingerprint = ArtimationFingerprint.ComputeConnection(connection.ServiceType,
            ArtimationGovernanceRules.NormalizeConnectionDraft(connection.ServiceType, new(
                connectionVersion.CloudEnvironment, connectionVersion.AuthenticationMode, connectionVersion.CredentialReference,
                JsonSerializer.Deserialize<string[]>(connectionVersion.ApprovedHostsJson)!,
                JsonSerializer.Deserialize<string[]>(connectionVersion.ApprovedScopesJson)!,
                JsonSerializer.Deserialize<string[]>(connectionVersion.ApprovedFileRootsJson)!,
                JsonSerializer.Deserialize<string[]>(connectionVersion.ApprovedRegistryRootsJson)!,
                connectionVersion.MetadataJson)));

        db.ArtimationConnections.Add(
            connection);

        db.ArtimationConnectionVersions.Add(
            connectionVersion);

        var compiledPlan =
            ArtimationWorkflowCompiler.Compile(
                ArtimationWorkflowSchemaVersions.LegacySequential,
                """
                {
                  "steps": [
                    {
                      "kind": "Screenshot",
                      "selector": "#evidence"
                    }
                  ]
                }
                """,
                ArtimationRunnerTypes.Web,
                "microsoft.graph");

        var compiledPlanJson =
            ArtimationFingerprint.CanonicalizeJson(
                JsonSerializer.Serialize(
                    compiledPlan.Plan,
                    new JsonSerializerOptions(
                        JsonSerializerDefaults.Web)));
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
                    "DirectMember",
                ArtifactDefinitionId =
                    Guid.NewGuid(),
                ArtifactDefinitionVersionId =
                    Guid.NewGuid(),
                ArtifactDefinitionFingerprint =
                    new string('a', 64),
                ArtifactMappingFingerprint =
                    new string('c', 64),
                ArtimationDefinitionId =
                    Guid.NewGuid(),
                ArtimationVersionId =
                    Guid.NewGuid(),
                RecipeSourceType =
                    "Organization",
                RecipeOwnerOrganizationId =
                    target,
                RecipeFingerprint =
                    new string('d', 64),
                                ExecutablePlanSchemaVersion =
                    compiledPlan.Plan.PlanSchemaVersion,
                ExecutablePlanJson =
                    compiledPlanJson,
                ExecutablePlanFingerprint =
                    compiledPlan.Plan.Fingerprint,
                WorkflowCompatibilityMode =
                    compiledPlan.Plan.CompatibilityMode,RunnerType =
                    ArtimationRunnerTypes.Web,
                ServiceType =
                    "microsoft.graph",
                ConnectionId =
                    connection.Id,
                ConnectionVersionId =
                    connectionVersion.Id,
                ConnectionFingerprint =
                    connectionVersion.Fingerprint,
                CloudEnvironment =
                    "Commercial",
                DestinationProfileFingerprint =
                    new string('e', 64),
                BindingFingerprint =
                    new string('f', 64)
            };

        db.ArtimationExecutionBindings.Add(
            binding);

        await db.SaveChangesAsync();

        return new JobFixture(
            db,
            target,
            actor,
            connection,
            binding,
            maxAttempts);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "artimation-job-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(options);
    }

    internal sealed class JobFixture
        : IAsyncDisposable
    {
        public JobFixture(
            TenantDbContext db,
            Guid targetOrganizationId,
            ArtimationActorContext actor,
            ArtimationConnection connection,
            ArtimationExecutionBinding binding,
            int maxAttempts)
        {
            Db = db;
            TargetOrganizationId =
                targetOrganizationId;
            Actor = actor;
            Connection = connection;
            Binding = binding;
            MaxAttempts = maxAttempts;
        }

        public TenantDbContext Db { get; }

        public Guid TargetOrganizationId
        {
            get;
        }

        public ArtimationActorContext Actor
        {
            get;
        }

        public ArtimationConnection Connection
        {
            get;
        }

        public ArtimationExecutionBinding Binding
        {
            get;
        }

        public int MaxAttempts { get; }

        public CreateArtimationJobCommand
            CreateCommand()
        {
            return new CreateArtimationJobCommand(
                Binding.Id,
                "job:" +
                    Binding.ExecutionId
                        .ToString("N"),
                MaxAttempts,
                5,
                60,
                Actor);
        }

        public ValueTask DisposeAsync()
        {
            return Db.DisposeAsync();
        }
    }
}