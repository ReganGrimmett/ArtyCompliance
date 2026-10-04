using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artifacts;

// Deterministic contract fixture. InMemory and explicit trusted test fences do not
// prove PostgreSQL row locks/rollback or real provider byte verification.
internal sealed class ArtifactStorageQuotaFixture : IAsyncDisposable
{
    private readonly DbContextOptions<TenantDbContext> _options = new DbContextOptionsBuilder<TenantDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
    internal TenantDbContext Db { get; }
    internal Guid Target { get; } = Guid.NewGuid();
    internal Artifact Artifact { get; private set; } = null!;
    internal ArtifactUploadLimits Limits { get; } = ArtifactUploadLimits.Default with
    { MaxFileBytes = 100, TenantQuotaBytes = 100, MaxBatchBytes = 60, PartSizeBytes = 10 };
    internal TestScopes Scopes { get; } = new();
    internal TestBudgets Budgets { get; } = new();
    internal StorageStore Storage { get; } = new();
    internal DefinitionActorContext Actor => new(Guid.Parse("11111111-1111-1111-1111-111111111111"), Target, "DirectMember", null, null);
    private ArtifactStorageQuotaFixture() { Db = new(_options); }
    internal static async Task<ArtifactStorageQuotaFixture> CreateAsync()
    {
        var f = new ArtifactStorageQuotaFixture();
        f.Artifact = await f.AddArtifactAsync();
        return f;
    }
    internal TenantDbContext Open() => new(_options);
    internal async Task<Artifact> AddArtifactAsync()
    {
        var row = new Artifact { OwnerOrganizationId = Target, OwnershipKind = "Organization", Name = "Quota contract fixture", Status = ArtifactLifecycleStates.Pending };
        Db.Artifacts.Add(row); await Db.SaveChangesAsync(); Db.ChangeTracker.Clear(); return row;
    }
    internal StartArtifactUploadCommand Command(long bytes = 10, Guid? operation = null, Guid? artifact = null, Guid? batch = null) =>
        new(Target, null, artifact ?? Artifact.Id, operation ?? Guid.NewGuid(), batch, "evidence.pdf", "application/pdf", bytes, new string('a',64), Actor);
    internal ArtifactUploadTenantService Service(TenantDbContext? db = null, ArtifactUploadLimits? limits = null)
    {
        var context = db ?? Db; var policy = limits ?? Limits;
        return new(context, new Bindings(this, context), Scopes, new(policy, Budgets), policy);
    }
    internal ArtifactStorageQuotaTenantService Quota(ArtifactUploadLimits? limits = null) => new(limits ?? Limits, Budgets);
    internal IArtifactObjectStorageBindingSessionFactory BindingsFor(TenantDbContext db) => new Bindings(this, db);
    internal async Task<ArtifactUploadSessionResult> StartAndRecordAsync(long bytes = 10)
    {
        var service = Service(); var started = await service.StartAsync(Command(bytes));
        for (var number = 1; number <= started.PartCount; number++)
            started = await service.RecordPartAsync(new(Target, null, Artifact.Id, started.UploadSessionId, number,
                Math.Min(bytes - (long)(number - 1) * Limits.PartSizeBytes, Limits.PartSizeBytes), new string('a',64), "etag-" + number, Actor));
        return started;
    }
    internal async Task<string> SnapshotAsync()
    {
        await using var db = Open();
        return ArtimationFingerprint.ComputeObject(new
        {
            Sessions = await db.ArtifactUploadSessions.AsNoTracking().OrderBy(value=>value.Id).ToArrayAsync(),
            Parts = await db.ArtifactUploadParts.AsNoTracking().OrderBy(value=>value.Id).ToArrayAsync(),
            Reservations = await db.ArtifactStorageAdmissionReservations.AsNoTracking().OrderBy(value=>value.Id).ToArrayAsync(),
            Settlements = await db.ArtifactStorageAdmissionSettlements.AsNoTracking().OrderBy(value=>value.Id).ToArrayAsync(),
            Versions = await db.ArtifactVersions.AsNoTracking().OrderBy(value=>value.Id).ToArrayAsync(),
            Files = await db.ArtifactFiles.AsNoTracking().OrderBy(value=>value.Id).ToArrayAsync(),
            Events = await db.ArtifactLifecycleEvents.AsNoTracking().OrderBy(value=>value.Id).ToArrayAsync()
        });
    }
    public ValueTask DisposeAsync() => Db.DisposeAsync();

    internal sealed class TestScopes : IArtifactStorageAdmissionScopeFactory
    {
        private readonly Dictionary<TenantDbContext, Owned> _owned = new();
        internal Func<CancellationToken,Task> FinalCheck { get; set; } = _ => Task.CompletedTask;
        internal bool Held(TenantDbContext db) => _owned.TryGetValue(db,out var owner) && owner.IsHeld;
        public Task<ArtifactStorageAdmissionScope> OpenOrdinaryAsync(TenantDbContext db, Guid target, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || target == Guid.Empty)
                throw ArtifactStorageAdmissionScope.InvalidScope();
            var owner = new Owned(db,target); _owned[db] = owner;
            return Task.FromResult(new ArtifactStorageAdmissionScope(db,target,owner,FinalCheck));
        }
        public Task<ArtifactStorageAdmissionScope> OpenInvocationAsync(ArtimationRunnerLeaseOperationScope operation,CancellationToken ct) =>
            throw new ArtifactObjectStorageUnavailableException("This test fence cannot grant invocation authority.");
        private sealed class Owned(TenantDbContext db,Guid target) : IArtifactStorageAdmissionOwnedFence
        {
            private bool _ended;
            public TenantDbContext Db => db;
            public Guid Target => target;
            public bool IsHeld => !_ended;
            public string AdmissionOwnerKind => ArtifactStorageQuotaOwnerKinds.OrdinaryUpload;
            public void RequireOwner(ArtifactStorageQuotaAdmission admission)
            { if (admission.TargetOrganizationId != target || admission.OwnerKind != AdmissionOwnerKind) throw ArtifactStorageAdmissionScope.InvalidScope(); }
            public Task CommitAsync(CancellationToken ct) { ct.ThrowIfCancellationRequested(); _ended=true; return Task.CompletedTask; }
            public ValueTask DisposeAsync() { _ended=true; return ValueTask.CompletedTask; }
        }
    }
    internal sealed class TestBudgets : IArtifactStorageAdmissionBudgetFenceProvider
    {
        private readonly SemaphoreSlim _mutex = new(1,1);
        public async Task<IArtifactStorageAdmissionBudgetFence> AcquireAsync(ArtifactStorageAdmissionScope scope,CancellationToken ct)
        { scope.RequireHeld(false); await _mutex.WaitAsync(ct); return new Budget(scope.Db,scope.Target,_mutex); }
        private sealed class Budget(TenantDbContext db,Guid target,SemaphoreSlim mutex) : IArtifactStorageAdmissionBudgetFence
        {
            private bool _ended;
            public TenantDbContext Db => db;
            public Guid Target => target;
            public bool IsHeld => !_ended;
            public ValueTask DisposeAsync() { if (!_ended) { _ended=true; mutex.Release(); } return ValueTask.CompletedTask; }
        }
    }
    private sealed class Bindings(ArtifactStorageQuotaFixture f,TenantDbContext db) : IArtifactObjectStorageBindingSessionFactory
    {
        public Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid target,CancellationToken ct=default) =>
            OpenRegisteredAsync(target,f.Storage.CurrentBinding,f.Storage.Pins[f.Storage.CurrentBinding],ct);
        public Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid target,Guid id,string hash,CancellationToken ct=default)
        {
            ct.ThrowIfCancellationRequested();
            if (target != f.Target || f.Storage.Disabled.Contains(id) || !f.Storage.Pins.TryGetValue(id,out var actual) || hash!=actual)
                throw new ArtifactObjectStorageUnavailableException("Synthetic original storage registration unavailable.");
            return Task.FromResult(new ArtifactObjectStorageBindingSession(target,id,hash,new Provider(f,db,id)));
        }
    }
    internal sealed class StorageStore
    {
        internal Guid CurrentBinding { get; set; } = Guid.NewGuid();
        internal Dictionary<Guid,string> Pins { get; } = new();
        internal HashSet<Guid> Disabled { get; } = [];
        internal Dictionary<Guid,ArtifactObjectStorageSessionRequest> Sessions { get; } = [];
        internal HashSet<Guid> Aborted { get; } = [];
        internal List<Guid> UsedBindings { get; } = [];
        internal int BeginCalls,PartCalls,CompleteCalls,AbortCalls,DeleteCalls;
        internal bool FailBegin,FailComplete,FailDelete,WrongCompleteHash,WrongCompleteKey,WrongDeleteKey;
        internal TimeSpan PartLifetime { get; set; } = TimeSpan.FromMinutes(1);
        internal Func<Task>? OnComplete { get; set; }
        internal Func<Task>? OnBegin { get; set; }
        internal Func<Task>? OnDelete { get; set; }
        internal StorageStore() { Pins[CurrentBinding] = new string('b',64); }
    }
    private sealed class Provider(ArtifactStorageQuotaFixture f,TenantDbContext db,Guid binding) : IArtifactObjectStorage
    {
        private void Enter(Guid target)
        { Assert.Equal(f.Target,target); Assert.False(f.Scopes.Held(db)); Assert.Null(db.Database.CurrentTransaction); f.Storage.UsedBindings.Add(binding); }
        public async Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest value,CancellationToken ct=default)
        {
            Enter(value.OrganizationId); f.Storage.BeginCalls++;
            if (f.Storage.Sessions.TryGetValue(value.UploadSessionId,out var old)) Assert.Equal(old,value);
            else f.Storage.Sessions[value.UploadSessionId]=value;
            if (f.Storage.OnBegin is not null) await f.Storage.OnBegin();
            ct.ThrowIfCancellationRequested(); if(f.Storage.FailBegin) throw Unavailable();
            return new("provider-"+value.UploadSessionId.ToString("N"));
        }
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest value,CancellationToken ct=default)
        {
            Enter(value.OrganizationId); f.Storage.PartCalls++;
            return Task.FromResult(new ArtifactObjectStoragePartDestination("https://objects.synthetic.invalid/part",DateTime.UtcNow.Add(f.Storage.PartLifetime),new Dictionary<string,string>()));
        }
        public async Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest value,CancellationToken ct=default)
        {
            Enter(value.OrganizationId); f.Storage.CompleteCalls++;
            if (f.Storage.OnComplete is not null) await f.Storage.OnComplete();
            ct.ThrowIfCancellationRequested(); if(f.Storage.FailComplete || f.Storage.Aborted.Contains(value.UploadSessionId)) throw Unavailable();
            return new(f.Storage.WrongCompleteKey?"wrong-key":value.StorageObjectKey,value.Parts.Sum(part=>part.Bytes),
                f.Storage.WrongCompleteHash?new string('c',64):new string('a',64)){ObjectVersion="synthetic-version"};
        }
        public Task AbortAsync(Guid target,Guid owner,string provider,string key,CancellationToken ct=default)
        { Enter(target); f.Storage.AbortCalls++; f.Storage.Aborted.Add(owner); return Task.CompletedTask; }
        public async Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest value,CancellationToken ct=default)
        {
            Enter(value.OrganizationId); f.Storage.DeleteCalls++; if(f.Storage.OnDelete is not null) await f.Storage.OnDelete();
            ct.ThrowIfCancellationRequested(); if(f.Storage.FailDelete) throw Unavailable();
            return new(f.Storage.WrongDeleteKey?"wrong-delete-key":value.StorageObjectKey,true);
        }
        private static ArtifactObjectStorageUnavailableException Unavailable()=>new("Synthetic provider contract unavailable.");
    }
}