using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;

namespace Arty.Api.Tests.Artifacts;

// Explicit test authority only. InMemory does not provide PostgreSQL transaction
// rollback or row locks; production admission never registers these scopes.
internal sealed class ArtifactUploadTestAdmission : IArtifactUploadTenantServiceFactory
{
    private readonly Guid _target;
    private readonly IArtifactObjectStorage _storage;
    private readonly ArtifactUploadLimits _limits;
    private readonly TestScopes _scopes;
    private readonly TestBudgets _budgets = new();
    private readonly Dictionary<Guid, ArtifactObjectStorageSessionRequest> _owners = new();
    private readonly Dictionary<Guid, string> _providerIds = new();
    private readonly HashSet<Guid> _aborted = [];
    internal Guid BindingId { get; } = Guid.Parse("c72caf1e-cbd6-4e5a-80fa-779e88562841");
    internal string BindingFingerprint { get; }
    internal int CurrentBindingReads { get; private set; }
    internal int RegisteredBindingReads { get; private set; }
    internal int ProviderCalls { get; private set; }

    internal ArtifactUploadTestAdmission(Guid target, IArtifactObjectStorage storage, ArtifactUploadLimits? limits = null)
    {
        if (target == Guid.Empty) throw new ArgumentException("An explicit test Target is required.", nameof(target));
        _target = target;
        _scopes = new TestScopes(target);
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _limits = limits ?? ArtifactUploadLimits.Default;
        BindingFingerprint = ArtimationFingerprint.ComputeObject(new
        { OrganizationId = target, BindingId, ProviderKind = "ExplicitSyntheticTestProvider", SchemaVersion = 1 });
    }

    internal static ArtifactUploadTenantService CreateService(TenantDbContext db, Guid target,
        IArtifactObjectStorage storage, ArtifactUploadLimits? limits = null) =>
        new ArtifactUploadTestAdmission(target, storage, limits).Create(db);

    public ArtifactUploadTenantService Create(TenantDbContext db) => new(db, new Bindings(this, db), _scopes,
        new ArtifactStorageQuotaTenantService(_limits, _budgets), _limits);

    private sealed class Bindings(ArtifactUploadTestAdmission factory, TenantDbContext db)
        : IArtifactObjectStorageBindingSessionFactory
    {
        public Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid target, CancellationToken ct = default)
        {
            factory.CurrentBindingReads++;
            return OpenRegisteredAsync(target, factory.BindingId, factory.BindingFingerprint, ct);
        }
        public Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid target, Guid id, string fingerprint,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            factory.RegisteredBindingReads++;
            if (target != factory._target || id != factory.BindingId || fingerprint != factory.BindingFingerprint)
                throw new ArtifactObjectStorageUnavailableException("The exact synthetic storage registration is unavailable.");
            return Task.FromResult(new ArtifactObjectStorageBindingSession(target, id, fingerprint, new Provider(factory, db)));
        }
    }

    private sealed class Provider(ArtifactUploadTestAdmission factory, TenantDbContext db) : IArtifactObjectStorage
    {
        private void Enter(Guid target, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Assert.Equal(factory._target, target);
            Assert.False(factory._scopes.Held(db));
            Assert.False(factory._budgets.Held(db));
            Assert.Null(db.Database.CurrentTransaction);
            Assert.False(db.ChangeTracker.HasChanges());
            factory.ProviderCalls++;
        }
        private ArtifactObjectStorageSessionRequest Owner(Guid target, Guid id, string key, string provider)
        {
            Assert.True(factory._owners.ContainsKey(id));
            var owner = factory._owners[id];
            Assert.Equal(target, owner.OrganizationId);
            Assert.Equal(key, owner.StorageObjectKey);
            Assert.True(factory._providerIds.TryGetValue(id, out var observed));
            Assert.Equal(observed, provider);
            return owner;
        }
        public async Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest request, CancellationToken ct = default)
        {
            Enter(request.OrganizationId, ct);
            if (factory._owners.TryGetValue(request.UploadSessionId, out var existing)) Assert.Equal(existing, request);
            else factory._owners.Add(request.UploadSessionId, request);
            var result = await factory._storage.BeginAsync(request, ct);
            if (factory._providerIds.TryGetValue(request.UploadSessionId, out var provider)) Assert.Equal(provider, result.ProviderSessionId);
            else factory._providerIds.Add(request.UploadSessionId, result.ProviderSessionId);
            return result;
        }
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest request, CancellationToken ct = default)
        {
            Enter(request.OrganizationId, ct);
            var owner = Owner(request.OrganizationId, request.UploadSessionId, request.StorageObjectKey, request.ProviderSessionId);
            Assert.DoesNotContain(request.UploadSessionId, factory._aborted);
            Assert.InRange(request.PartNumber, 1, owner.PartCount);
            Assert.InRange(request.ExpectedBytes, 1, owner.ExpectedBytes);
            Assert.True(request.MaximumExpiresAtUtc.HasValue);
            return factory._storage.AuthorizePartAsync(request, ct);
        }
        public Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest request, CancellationToken ct = default)
        {
            Enter(request.OrganizationId, ct);
            var owner = Owner(request.OrganizationId, request.UploadSessionId, request.StorageObjectKey, request.ProviderSessionId);
            if (factory._aborted.Contains(request.UploadSessionId))
                throw new ArtifactObjectStorageUnavailableException("The synthetic provider session is durably aborted.");
            Assert.Equal(owner.PartCount, request.Parts.Count);
            Assert.Equal(owner.ExpectedBytes, request.Parts.Sum(value => value.Bytes));
            return factory._storage.CompleteAsync(request, ct);
        }
        public async Task AbortAsync(Guid target, Guid id, string provider, string key, CancellationToken ct = default)
        {
            Enter(target, ct); _ = Owner(target, id, key, provider);
            await factory._storage.AbortAsync(target, id, provider, key, ct);
            factory._aborted.Add(id);
        }
        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest request, CancellationToken ct = default)
        {
            Enter(request.OrganizationId, ct);
            var owner = Assert.Single(factory._owners.Values.Where(value => value.OrganizationId == request.OrganizationId &&
                value.StorageObjectKey == request.StorageObjectKey));
            Assert.Contains(owner.UploadSessionId, factory._aborted);
            Assert.Equal(owner.ExpectedBytes, request.ExpectedBytes);
            Assert.Equal(owner.ExpectedSha256, request.ExpectedSha256);
            // The original fake must perform its own Delete contract. No helper-created
            // receipt can falsely release a reservation after unsupported cleanup.
            return factory._storage.DeleteAsync(request, ct);
        }
    }

    private sealed class TestScopes(Guid registeredTarget) : IArtifactStorageAdmissionScopeFactory
    {
        private readonly Dictionary<TenantDbContext, Owned> _owners = new();
        internal bool Held(TenantDbContext db) => _owners.TryGetValue(db, out var owner) && owner.IsHeld;
        public Task<ArtifactStorageAdmissionScope> OpenOrdinaryAsync(TenantDbContext db, Guid target, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (target != registeredTarget || target == Guid.Empty || db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null ||
                System.Transactions.Transaction.Current is not null || Held(db)) throw ArtifactStorageAdmissionScope.InvalidScope();
            var owner = new Owned(db, target); _owners[db] = owner;
            return Task.FromResult(new ArtifactStorageAdmissionScope(db, target, owner, static ct =>
            { ct.ThrowIfCancellationRequested(); return Task.CompletedTask; }));
        }
        public Task<ArtifactStorageAdmissionScope> OpenInvocationAsync(ArtimationRunnerLeaseOperationScope operation, CancellationToken ct) =>
            throw new ArtifactObjectStorageUnavailableException("An ordinary test scope cannot grant invocation authority.");
        private sealed class Owned(TenantDbContext db, Guid target) : IArtifactStorageAdmissionOwnedFence
        {
            private bool _ended;
            public TenantDbContext Db => db;
            public Guid Target => target;
            public string AdmissionOwnerKind => ArtifactStorageQuotaOwnerKinds.OrdinaryUpload;
            public bool IsHeld => !_ended;
            public void RequireOwner(ArtifactStorageQuotaAdmission admission)
            {
                if (!IsHeld || admission.TargetOrganizationId != target || admission.OwnerKind != AdmissionOwnerKind)
                    throw ArtifactStorageAdmissionScope.InvalidScope();
            }
            public Task CommitAsync(CancellationToken ct) { ct.ThrowIfCancellationRequested(); _ended = true; return Task.CompletedTask; }
            public ValueTask DisposeAsync() { _ended = true; return ValueTask.CompletedTask; }
        }
    }
    private sealed class TestBudgets : IArtifactStorageAdmissionBudgetFenceProvider
    {
        private readonly SemaphoreSlim _mutex = new(1, 1);
        private readonly HashSet<TenantDbContext> _held = [];
        internal bool Held(TenantDbContext db) => _held.Contains(db);
        public async Task<IArtifactStorageAdmissionBudgetFence> AcquireAsync(ArtifactStorageAdmissionScope scope, CancellationToken ct)
        {
            scope.RequireHeld(false); await _mutex.WaitAsync(ct);
            Assert.True(_held.Add(scope.Db)); return new Budget(this, scope.Db, scope.Target);
        }
        private sealed class Budget(TestBudgets owner, TenantDbContext db, Guid target) : IArtifactStorageAdmissionBudgetFence
        {
            private bool _ended;
            public TenantDbContext Db => db;
            public Guid Target => target;
            public bool IsHeld => !_ended;
            public ValueTask DisposeAsync()
            {
                if (!_ended) { _ended = true; Assert.True(owner._held.Remove(db)); owner._mutex.Release(); }
                return ValueTask.CompletedTask;
            }
        }
    }
}