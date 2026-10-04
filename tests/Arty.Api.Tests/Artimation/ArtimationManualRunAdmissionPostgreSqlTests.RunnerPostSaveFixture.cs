using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed class RunnerPostSaveHarness : IAsyncDisposable
    {
        private readonly ArtimationConnectionControlPlaneScope _central;
        internal ArtimationInvocationLease Lease { get; private set; } = null!;
        internal ArtimationRunnerLeaseRequest Envelope { get; private set; } = null!;
        internal HttpContext Request { get; } = new DefaultHttpContext();
        internal ArtimationRunnerLeaseOperationService Service { get; }
        internal ArtimationDispatcherTenantService Dispatcher { get; }
        internal RunnerOperationTenants RuntimeScopes { get; }
        internal Guid BindingId { get; private set; }
        internal string IdentityFingerprint { get; private set; } = string.Empty;
        private RunnerPostSaveHarness(Fixture f, ArtimationConnectionControlPlaneScope central, IInterceptor? gate)
        {
            _central = central;
            var registry = new ArtimationRunnerRegistryService(central.Db);
            var capacity = new ArtimationRunnerCapacityLeaseService(central.Db);
            Dispatcher = new(registry, capacity, f.Authority);
            var journal = new ArtimationInvocationJournalTenantService(f.Authority);
            var review = new ArtimationHumanReviewRuntimeTenantService(new RunnerPostSaveNoHumanContext(),
                new ArtimationReviewCapacityLeaseReleaser(capacity), TimeProvider.System);
            var workflow = new ArtimationWorkflowExecutionTenantService(journal, TimeProvider.System, review, null, f.Authority);
            RuntimeScopes = new(f, gate);
            var authority = new ArtimationRunnerLeaseOperationAuthority(new(central.Db, registry), f.ControlPlanes, RuntimeScopes);
            Service = new(authority, Dispatcher, workflow, f.Authority);
        }
        internal static async Task<RunnerPostSaveHarness> CreateAsync(Fixture f, bool legacy, bool review, IInterceptor? gate, CancellationToken ct)
        {
            var central = await f.ControlPlanes.OpenAsync(ct); var run = new RunnerPostSaveHarness(f, central, gate);
            try
            {
                var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
                await SeedRunnerOperationActorAsync(f, central.Db, ct);
                ArtimationRunnerPrincipalValidator.BindRequest(run.Request, enrolled.Principal);
                await using var db = f.OpenTenant();
                var command = review ? await RunnerPostSaveReviewCommandAsync(f, db, legacy, ct) : f.Command("runner-post-save", legacy);
                var admitted = await f.Service().AdmitManualAsync(db, f.Target, command, f.Current, ct);
                db.ChangeTracker.Clear();
                var pin = await WorkloadPinAsync(f, central.Db, enrolled.Principal, ct);
                var lease = await run.Dispatcher.ClaimNextForWorkloadAsync(db, f.Target, pin, ct);
                Assert.NotNull(lease); Assert.Equal(admitted.Job.Id, lease!.JobId);
                run.Lease = new(lease.JobId, lease.AttemptId, enrolled.Registration.RunnerInstanceId, lease.LeaseToken);
                run.Envelope = new(lease.LeaseToken, enrolled.Registration.ProtocolVersion, enrolled.Registration.ApplicationVersion, enrolled.Registration.BuildSha256);
                run.BindingId = pin.BindingId; run.IdentityFingerprint = pin.IdentityFingerprint;
                return run;
            }
            catch { await run.DisposeAsync(); throw; }
        }
        public ValueTask DisposeAsync() => _central.DisposeAsync();
    }

    private static async Task<AdmitManualArtimationRunCommand> RunnerPostSaveReviewCommandAsync(Fixture f, TenantDbContext db, bool legacy, CancellationToken ct)
    {
        var actor = new ArtimationActorContext(f.UserId, f.Target, f.Target, "DirectMember", null, null);
        var recipes = new ArtimationRecipeTenantService(db);
        var created = await recipes.CreateAsync(new("post-save-review", ArtimationRecipeSourceTypes.Organization, f.Target, f.Target, actor), ct);
        var graph = "{\"graphVersion\":2,\"entryNodeId\":\"root\",\"nodes\":[{\"id\":\"root\",\"type\":\"attempt-group\",\"attempts\":[\"a\"],\"accept\":{\"validator\":\"expression.boolean\",\"validatorVersion\":1,\"expression\":\"outputs.last.result != null\"},\"onExhausted\":\"ManualReview\"},{\"id\":\"a\",\"type\":\"action\",\"actionType\":\"windows.system-info\",\"actionVersion\":1}]}";
        var saved = await recipes.SaveDraftAsync(new(created.Id, created.ConcurrencyToken,
            new("Post-Save review acceptance", null, ArtimationWorkflowSchemaVersions.Graph, ArtimationRunnerTypes.Windows,
                "microsoft.graph", graph, ["Commercial"], ["graph.microsoft.com"]), actor), ct);
        var published = await recipes.PublishAsync(new(created.Id, saved.ConcurrencyToken, actor), ct);
        var draft = new ArtifactDefinitionDraft("Post-Save review evidence", null, "evidence", ArtifactRequirementLevels.Required,
            ArtifactCollectionMethods.Automatic, null, "{}", null, null, published.ArtimationDefinitionId, published.ArtimationVersionId, null, null, [], []);
        var validation = ArtifactDefinitionValidator.Validate(draft);
        Assert.True(validation.IsValid, string.Join(",", validation.Errors.Select(value => value.Code)));
        var artifact = new ArtifactDefinition { Key = "post-save-review-artifact", SourceType = ArtifactDefinitionSourceTypes.Customer,
            SourceOrganizationId = f.Target, Status = "Published", CurrentPublishedVersionNumber = 1 };
        var version = new ArtifactDefinitionVersion { ArtifactDefinitionId = artifact.Id, Definition = artifact, VersionNumber = 1,
            Name = draft.Name, ArtifactType = draft.ArtifactType, RequirementLevel = draft.RequirementLevel, CollectionMethod = draft.CollectionMethod,
            ExpectedEvidenceMetadataJson = draft.ExpectedEvidenceMetadataJson, ArtimationDefinitionId = published.ArtimationDefinitionId,
            ArtimationVersionId = published.ArtimationVersionId, Fingerprint = ArtifactDefinitionFingerprint.Compute(draft), PublishedByUserId = f.UserId };
        db.AddRange(artifact, version, new ArtifactDefinitionApplicabilityRule { ArtifactDefinitionVersionId = version.Id });
        await db.SaveChangesAsync(ct); db.ChangeTracker.Clear();
        return f.Command("runner-post-save-review", legacy) with { ArtifactDefinitionId = artifact.Id, ArtifactDefinitionVersionId = version.Id };
    }

    private sealed class RunnerPostSaveNoHumanContext : ICurrentSecurityContext
    {
        public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Dedicated workload execution must not reconstruct a synthetic human request context.");
    }

    private sealed class RunnerPostSaveGate(string operation) : SaveChangesInterceptor
    {
        internal bool Armed { get; set; }
        internal int Calls { get; private set; }
        internal int SavedCount { get; private set; }
        internal bool HadOwnedTransaction { get; private set; }
        internal TenantDbContext? Context { get; private set; }
        private int _selected;
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Armed && eventData.Context is TenantDbContext db && Matches(db) && Interlocked.CompareExchange(ref _selected, 1, 0) == 0)
            {
                Context = db; HadOwnedTransaction = db.Database.CurrentTransaction is not null;
            }
            return ValueTask.FromResult(result);
        }
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
            CancellationToken cancellationToken = default)
        {
            if (ReferenceEquals(Context, eventData.Context) && Interlocked.CompareExchange(ref _selected, 2, 1) == 1)
            {
                Calls++; SavedCount = result; Entered.TrySetResult(true);
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return result;
        }
        private bool Matches(TenantDbContext db) => operation switch
        {
            "start" => db.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.State == EntityState.Modified && value.Entity.State == ArtimationAttemptStates.Running),
            "begin" => db.ChangeTracker.Entries<ArtimationActionInvocation>().Any(value => value.State == EntityState.Added),
            "invocation-success" => db.ChangeTracker.Entries<ArtimationActionInvocation>().Any(value => value.State == EntityState.Modified && value.Entity.State == ArtimationInvocationStates.Succeeded),
            "invocation-failure" => db.ChangeTracker.Entries<ArtimationActionInvocation>().Any(value => value.State == EntityState.Modified && value.Entity.State == ArtimationInvocationStates.Failed),
            "workflow-success" => db.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.State == EntityState.Modified && value.Entity.State == ArtimationAttemptStates.Succeeded),
            "cancellation" => db.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.State == EntityState.Modified && value.Entity.State == ArtimationAttemptStates.Cancelled),
            "review" => db.ChangeTracker.Entries<ArtimationHumanReviewRequest>().Any(value => value.State == EntityState.Added),
            _ => throw new InvalidOperationException("Unknown bounded post-Save gate.")
        };
    }

    private static async Task<string> RunnerPostSaveHistoryAsync(Fixture f, CancellationToken ct)
    {
        await using var db = f.OpenTenant();
        return ArtimationFingerprint.ComputeObject(new
        {
            Bindings = await db.ArtimationExecutionBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Receipts = await db.ArtimationRunAdmissions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Jobs = await db.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Attempts = await db.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Nodes = await db.ArtimationJobNodeStates.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Invocations = await db.ArtimationActionInvocations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Events = await db.ArtimationInvocationEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Transitions = await db.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Reviews = await db.ArtimationHumanReviewRequests.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Decisions = await db.ArtimationHumanReviewDecisions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Audits = await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct)
        });
    }
    private sealed record RunnerPostSaveCapacity(string Identity, DateTime ExpiresAtUtc, DateTime? ReleasedAtUtc, string? ReleaseReason);
    private static async Task<RunnerPostSaveCapacity> RunnerPostSaveCapacityAsync(Fixture f, ArtimationInvocationLease lease, CancellationToken ct)
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var capacity = Assert.Single(await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(f.Target, capacity.TargetOrganizationId); Assert.Equal(lease.JobId, capacity.JobId);
        Assert.Equal(lease.AttemptId, capacity.AttemptId); Assert.Equal(lease.RunnerInstanceId, capacity.RunnerInstanceId); Assert.Equal(lease.LeaseToken, capacity.LeaseToken);
        return new(ArtimationFingerprint.ComputeObject(new { capacity.Id, capacity.RunnerInstanceId, capacity.TargetOrganizationId,
            capacity.JobId, capacity.AttemptId, capacity.LeaseToken, capacity.AcquiredAtUtc }), capacity.ExpiresAtUtc, capacity.ReleasedAtUtc, capacity.ReleaseReason);
    }
}