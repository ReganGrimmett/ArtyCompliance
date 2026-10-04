using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private static async Task RunScheduleOwnerAsync(Func<Fixture, TemporaryDatabase, CancellationToken, Task> test)
    {
        if (!Required) return;
        using var setupDeadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await Fixture.CreateAsync(setupDeadline.Token);
        await using var ownerDatabase = await TemporaryDatabase.CreateAsync("arty_241g_sched_owner_", setupDeadline.Token);
        await using (var setup = new TenantDbContext(ownerDatabase.Options<TenantDbContext>()))
            await setup.Database.MigrateAsync(setupDeadline.Token);
        using var bodyDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await test(fixture, ownerDatabase, bodyDeadline.Token);
    }
    private static ActiveSecurityContext ScheduleCurrent(Fixture f) => f.Current with
    {
        Permissions = new HashSet<string>(f.Current.Permissions.Concat(new[]
        {
            ArtyPermissions.Artimation.Schedule.Manage, ArtyPermissions.Artimation.Schedule.Pause,
            ArtyPermissions.Artimation.Schedule.Resume, ArtyPermissions.Assessment.View
        }), StringComparer.Ordinal)
    };
    private static ArtimationRunScheduleDraft ScheduleDraft(Fixture f, bool legacy = false) => new("Scheduled acceptance evidence",
        new(f.ArtifactId, f.ArtifactVersionId, legacy ? f.LegacyId : f.RuntimeId, legacy ? f.LegacyVersionId : f.RuntimeVersionId,
            MaxAttempts: 2, RetryBaseDelaySeconds: 5, TimeoutSeconds: 120),
        new(new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc), "UTC", "FREQ=DAILY", MisfireGraceSeconds: 300));
    private static ArtimationRunScheduleService ScheduleService(Fixture f, IArtimationPublishedRecipeAdmissionResolver? resolver = null) =>
        new(f.Authority, resolver ?? new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, f.RuntimeTenants), new ScheduleClock());
    private sealed class ScheduleClock : TimeProvider
    {
        // Deliberately non-microsecond input: the service must seal the same instant PostgreSQL stores.
        public override DateTimeOffset GetUtcNow() => new(new DateTime(2026, 10, 4, 12, 0, 0, DateTimeKind.Utc).AddTicks(17));
    }
    private static async Task AssertScheduleRowsAsync(TenantDbContext db, int roots, int versions, int audits, CancellationToken ct)
    {
        Assert.Equal(roots, await db.ArtimationRunSchedules.CountAsync(ct));
        Assert.Equal(versions, await db.ArtimationRunScheduleVersions.CountAsync(ct));
        Assert.Equal(audits, await db.ArtimationRunScheduleAudits.CountAsync(ct));
    }
    private static async Task<(ArtimationRunScheduleState? State, Exception? Error)> ObserveScheduleAsync(Func<Task<ArtimationRunScheduleState>> operation)
    {
        try { return (await operation(), null); }
        catch (Exception exception) { return (null, exception); }
    }
    private sealed class FirstScheduleReadBarrier : DbCommandInterceptor
    {
        private int _reads;
        private readonly TaskCompletionSource<bool> _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int InitialReadCount => Math.Min(Volatile.Read(ref _reads), 2);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("artimation_run_schedules", StringComparison.Ordinal) &&
                command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                var count = Interlocked.Increment(ref _reads);
                if (count <= 2)
                {
                    if (count == 2) _both.TrySetResult(true);
                    await _both.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
                }
            }
            return result;
        }
    }
    private sealed class SchedulePublicationGate(IArtimationPublishedRecipeAdmissionResolver production, bool afterAcquire)
        : IArtimationPublishedRecipeAdmissionResolver
    {
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public ArtimationConnectionAuthorityLease? Connection { get; private set; }
        public void Release() => _release.TrySetResult(true);
        public async Task<ArtimationPublishedRecipeAdmissionLease> AcquireAsync(TenantDbContext targetDb, Guid target,
            Guid artifactId, Guid artifactVersionId, ArtimationConnectionAuthorityLease connectionAuthority, CancellationToken cancellationToken = default)
        {
            Connection = connectionAuthority;
            if (!afterAcquire)
            {
                _entered.TrySetResult(true); await _release.Task.WaitAsync(cancellationToken);
                return await production.AcquireAsync(targetDb, target, artifactId, artifactVersionId, connectionAuthority, cancellationToken);
            }
            var lease = await production.AcquireAsync(targetDb, target, artifactId, artifactVersionId, connectionAuthority, cancellationToken);
            try { _entered.TrySetResult(true); await _release.Task.WaitAsync(cancellationToken); return lease; }
            catch { await lease.DisposeAsync(); throw; }
        }
    }
    private sealed class ScheduleOwnerScopes(Guid owner, TemporaryDatabase database) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        public List<Guid> Requested { get; } = [];
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested(); Assert.Equal(owner, targetOrganizationId); Requested.Add(targetOrganizationId);
            var db = new TenantDbContext(database.Options<TenantDbContext>());
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
    private static async Task<ArtimationRunScheduleSelection> SeedTypedSchedulePublicationAsync(Fixture f, TenantDbContext recipeDb,
        Guid owner, bool provider, CancellationToken ct, Guid? artifactOwner = null)
    {
        var author = new ArtimationActorContext(f.UserId, owner, owner, "DirectMember", null, null);
        var recipes = new ArtimationRecipeTenantService(recipeDb);
        var created = await recipes.CreateAsync(new("schedule." + Guid.NewGuid().ToString("N"),
            provider ? ArtimationRecipeSourceTypes.Provider : ArtimationRecipeSourceTypes.Organization, owner, owner, author), ct);
        var draft = new ArtimationRecipeDraft("Schedule typed variables", "Canonical scheduling policy acceptance",
            ArtimationWorkflowSchemaVersions.Graph, ArtimationRunnerTypes.Windows, "microsoft.graph",
            """{"graphVersion":2,"entryNodeId":"root","variables":[{"name":"tenant","type":"string","required":false}],"nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""",
            ["Commercial"], ["graph.microsoft.com"]);
        var saved = await recipes.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, draft, author), ct);
        var recipe = await recipes.PublishAsync(new(created.Id, saved.ConcurrencyToken, author), ct);
        await using var targetDb = f.OpenTenant();
        var artifactDraft = new ArtifactDefinitionDraft("Schedule typed evidence", "Canonical complete import", "evidence",
            ArtifactRequirementLevels.Required, ArtifactCollectionMethods.Automatic, null, "{}", null, null,
            recipe.ArtimationDefinitionId, recipe.ArtimationVersionId, null, null, [], []);
        Assert.True(ArtifactDefinitionValidator.Validate(artifactDraft).IsValid);
        // This is the existing full-migration harness's trusted canonical Artifact import seam,
        // not an Artifact authoring acceptance claim. The complete draft and explicit applicability rule are sealed.
        var artifact = new ArtifactDefinition
        {
            Key = "schedule." + Guid.NewGuid().ToString("N"), SourceType = provider ? ArtifactDefinitionSourceTypes.Provider : ArtifactDefinitionSourceTypes.Customer,
            SourceOrganizationId = artifactOwner ?? owner, Status = "Published", CurrentPublishedVersionNumber = 1
        };
        var version = new ArtifactDefinitionVersion
        {
            ArtifactDefinitionId = artifact.Id, Definition = artifact, VersionNumber = 1, Name = artifactDraft.Name,
            Description = artifactDraft.Description, ArtifactType = artifactDraft.ArtifactType, RequirementLevel = artifactDraft.RequirementLevel,
            CollectionMethod = artifactDraft.CollectionMethod, ExpectedEvidenceMetadataJson = artifactDraft.ExpectedEvidenceMetadataJson,
            ArtimationDefinitionId = recipe.ArtimationDefinitionId, ArtimationVersionId = recipe.ArtimationVersionId,
            Fingerprint = ArtifactDefinitionFingerprint.Compute(artifactDraft), PublishedByUserId = f.UserId
        };
        targetDb.AddRange(artifact, version, new ArtifactDefinitionApplicabilityRule { ArtifactDefinitionVersionId = version.Id });
        await targetDb.SaveChangesAsync(ct);
        return new(artifact.Id, version.Id, f.RuntimeId, f.RuntimeVersionId,
            MaxAttempts: 2, RetryBaseDelaySeconds: 5, TimeoutSeconds: 120,
            InitialVariablesJson: "{ \"tenant\" : \"synthetic-jsonb-data\" }", SchedulingLimits: new());
    }
    private static async Task<(string Migration, string Previous, string Latest)> ScheduleMigrationAsync(TenantDbContext db, CancellationToken ct)
    {
        Assert.False(db.Database.HasPendingModelChanges());
        var assembly = db.GetService<IMigrationsAssembly>(); var migrations = db.Database.GetMigrations().ToArray();
        var migration = Assert.Single(assembly.Migrations, item => assembly.CreateMigration(item.Value, db.Database.ProviderName!)
            .UpOperations.OfType<CreateTableOperation>().Any(table => table.Name == "artimation_run_schedules"));
        var tables = assembly.CreateMigration(migration.Value, db.Database.ProviderName!).UpOperations.OfType<CreateTableOperation>().Select(table => table.Name).OrderBy(name => name).ToArray();
        Assert.Equal(new[] { "artimation_run_schedule_audit", "artimation_run_schedule_versions", "artimation_run_schedules" }, tables);
        var index = Array.IndexOf(migrations, migration.Key); Assert.True(index > 0);
        Assert.Contains(migration.Key, await db.Database.GetAppliedMigrationsAsync(ct));
        return (migration.Key, migrations[index - 1], migrations[^1]);
    }
}