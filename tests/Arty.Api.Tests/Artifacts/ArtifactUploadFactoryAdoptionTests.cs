using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactUploadFactoryAdoptionTests
{
    [Theory]
    [InlineData("start")]
    [InlineData("authorize")]
    [InlineData("record")]
    [InlineData("complete")]
    [InlineData("abort")]
    public async Task RawStorageConstructorCannotMutateOrClearCallerWorkWithoutAtomicFactory(string mutation)
    {
        await using var f = await Fixture.CreateAsync();
        var raw = new ArtifactUploadTenantService(f.Db, f.Storage, f.Limits);
        var before = await f.SnapshotAsync();
        var caller = new Artifact { Name = "Pending caller work", OwnerOrganizationId = f.Target, OwnershipKind = "Organization" };
        f.Db.Artifacts.Add(caller);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.MutateAsync(raw, mutation));
        Assert.Equal(before, await f.SnapshotAsync()); Assert.Equal(0, f.Storage.Calls);
        Assert.Same(caller, f.Db.Entry(caller).Entity); Assert.Equal(EntityState.Added, f.Db.Entry(caller).State);
        Assert.Null(f.Db.Database.CurrentTransaction);
        Assert.Equal(f.Session.Id, (await raw.GetAsync(f.Target, null, f.Artifact.Id, f.Session.Id)).UploadSessionId);
    }

    [Theory]
    [InlineData("authorize")]
    [InlineData("record")]
    [InlineData("complete")]
    [InlineData("abort")]
    public async Task HistoricalUnpinnedSessionRemainsReadableButCannotInferRemoteAuthorityOrReleaseCharge(string mutation)
    {
        await using var f = await Fixture.CreateAsync();
        var factory = new ArtifactUploadTestAdmission(f.Target, f.Storage, f.Limits);
        var service = factory.Create(f.Db); var before = await f.SnapshotAsync();
        Assert.Equal(f.Session.Id, (await service.GetAsync(f.Target, null, f.Artifact.Id, f.Session.Id)).UploadSessionId);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.MutateAsync(service, mutation));
        Assert.Equal(before, await f.SnapshotAsync()); Assert.Equal(0, f.Storage.Calls); Assert.Equal(0, factory.ProviderCalls);
        var row = await f.Db.ArtifactUploadSessions.AsNoTracking().SingleAsync();
        Assert.Null(row.StorageBindingId); Assert.Null(row.StorageBindingFingerprint);
        Assert.Empty(await f.Db.ArtifactStorageAdmissionReservations.ToArrayAsync());
        Assert.Empty(await f.Db.ArtifactStorageAdmissionSettlements.ToArrayAsync());
        Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactFiles.ToArrayAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    private sealed class Fixture : IAsyncDisposable
    {
        internal TenantDbContext Db { get; } = new(new DbContextOptionsBuilder<TenantDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        internal Guid Target { get; } = Guid.NewGuid();
        internal CountingStorage Storage { get; } = new();
        internal Artifact Artifact { get; private set; } = null!;
        internal ArtifactUploadSession Session { get; private set; } = null!;
        internal ArtifactUploadLimits Limits { get; } = ArtifactUploadLimits.Default with
        { PartSizeBytes = 10, TenantQuotaBytes = 1000, MaxBatchBytes = 1000 };
        internal DefinitionActorContext Actor => new(Guid.Parse("16b160f8-e59d-4332-ae0f-9d32582d3612"), Target, "DirectMember", null, null);
        internal static async Task<Fixture> CreateAsync()
        {
            var f = new Fixture();
            f.Artifact = new Artifact { OwnerOrganizationId = f.Target, OwnershipKind = "Organization", Name = "Historical evidence", Status = ArtifactLifecycleStates.Pending };
            f.Session = new ArtifactUploadSession
            {
                OrganizationId = f.Target, ArtifactId = f.Artifact.Id, OperationId = Guid.NewGuid(), Status = ArtifactUploadSessionStates.Uploading,
                OriginalFileName = "historical.pdf", NormalizedExtension = ".pdf", ContentType = "application/pdf", ExpectedBytes = 10,
                ExpectedSha256 = new string('a', 64), PartSizeBytes = 10, PartCount = 1, StorageObjectKey = "quarantine/historical-owner",
                ProviderSessionId = "historical-provider", CreatedByUserId = f.Actor.UserId, ActorOrganizationId = f.Target,
                AccessPath = "DirectMember", ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
            };
            f.Db.AddRange(f.Artifact, f.Session); await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear(); return f;
        }
        internal async Task MutateAsync(ArtifactUploadTenantService service, string mutation)
        {
            switch (mutation)
            {
                case "start": await service.StartAsync(new(Target, null, Artifact.Id, Guid.NewGuid(), null, "new.pdf", "application/pdf", 10, new string('a', 64), Actor)); break;
                case "authorize": await service.AuthorizePartAsync(new(Target, null, Artifact.Id, Session.Id, 1, Actor)); break;
                case "record": await service.RecordPartAsync(new(Target, null, Artifact.Id, Session.Id, 1, 10, new string('a', 64), "etag", Actor)); break;
                case "complete": await service.CompleteAsync(new(Target, null, Artifact.Id, Session.Id, Session.ConcurrencyToken, Actor)); break;
                case "abort": await service.AbortAsync(new(Target, null, Artifact.Id, Session.Id, Session.ConcurrencyToken, Actor)); break;
                default: throw new ArgumentOutOfRangeException(nameof(mutation));
            }
        }
        internal async Task<string> SnapshotAsync() => ArtimationFingerprint.ComputeObject(new
        {
            Artifacts = await Db.Artifacts.AsNoTracking().Select(value => new { value.Id, value.Name, value.Status, value.CurrentVersionId, value.ConcurrencyToken }).ToArrayAsync(),
            Sessions = await Db.ArtifactUploadSessions.AsNoTracking().ToArrayAsync(),
            Parts = await Db.ArtifactUploadParts.AsNoTracking().ToArrayAsync(),
            Reservations = await Db.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync(),
            Settlements = await Db.ArtifactStorageAdmissionSettlements.AsNoTracking().ToArrayAsync(),
            Versions = await Db.ArtifactVersions.AsNoTracking().ToArrayAsync(), Files = await Db.ArtifactFiles.AsNoTracking().ToArrayAsync(),
            Events = await Db.ArtifactLifecycleEvents.AsNoTracking().ToArrayAsync()
        });
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
    private sealed class CountingStorage : IArtifactObjectStorage
    {
        internal int Calls { get; private set; }
        private Exception Called() { Calls++; return new InvalidOperationException("An unadmitted historical provider must never be called."); }
        public Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest request, CancellationToken ct = default) => throw Called();
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest request, CancellationToken ct = default) => throw Called();
        public Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest request, CancellationToken ct = default) => throw Called();
        public Task AbortAsync(Guid target, Guid id, string provider, string key, CancellationToken ct = default) => throw Called();
        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest request, CancellationToken ct = default) => throw Called();
    }
}