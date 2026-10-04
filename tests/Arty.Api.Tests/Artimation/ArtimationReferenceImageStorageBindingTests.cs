using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Deployment;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Authority;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationReferenceImageStorageBindingTests
{
    [Fact]
    public async Task Exact_registration_is_used_when_current_storage_key_is_different()
    {
        await using var fixture = await Fixture.CreateAsync();
        var factory = new ArtifactObjectStorageBindingSessionFactory(fixture.Resolver, [fixture.Backend]);
        var current = await factory.OpenCurrentAsync(fixture.Owner);
        Assert.Equal(fixture.Current.Id, current.BindingId);
        var fingerprint = ArtimationFingerprint.ComputeObject(OrganizationStorageBindingResolver.Map(fixture.Historical));
        var historical = await factory.OpenRegisteredAsync(fixture.Owner, fixture.Historical.Id, fingerprint);
        await historical.Storage.BeginAsync(new(fixture.Owner, Guid.NewGuid(), "quarantine/reference", 70, new('a', 64), 1));
        Assert.Equal(fixture.Historical.Id, fixture.Backend.Observed!.Id);
        Assert.Equal("historical", fixture.Backend.Observed.BindingKey);
        Assert.Equal(fixture.Owner, fixture.Backend.Observed.OrganizationId);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => historical.Storage.BeginAsync(
            new(Guid.NewGuid(), Guid.NewGuid(), "foreign/key", 70, new('a', 64), 1)));
        Assert.Equal(1, fixture.Backend.BeginCount);
    }

    [Theory]
    [InlineData("foreign-owner")]
    [InlineData("changed-registration")]
    [InlineData("disabled")]
    [InlineData("missing")]
    [InlineData("ambiguous-backend")]
    public async Task Invalid_historical_registration_fails_before_provider_IO(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var fingerprint = ArtimationFingerprint.ComputeObject(OrganizationStorageBindingResolver.Map(fixture.Historical));
        if (mutation == "changed-registration") fixture.Historical.RootPrefix = "changed-root";
        if (mutation == "disabled") fixture.Historical.State = "Disabled";
        await fixture.Db.SaveChangesAsync();
        var factory = new ArtifactObjectStorageBindingSessionFactory(fixture.Resolver,
            mutation == "ambiguous-backend" ? [fixture.Backend, fixture.Backend] : [fixture.Backend]);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => factory.OpenRegisteredAsync(
            fixture.Owner, mutation == "missing" ? Guid.NewGuid() : mutation == "foreign-owner" ? fixture.Foreign.Id : fixture.Historical.Id,
            fingerprint));
        Assert.Equal(0, fixture.Backend.BeginCount);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required ArtyDbContext Db { get; init; }
        public required Guid Owner { get; init; }
        public required OrganizationStorageBinding Current { get; init; }
        public required OrganizationStorageBinding Historical { get; init; }
        public required OrganizationStorageBinding Foreign { get; init; }
        public Backend Backend { get; } = new();
        public OrganizationStorageBindingResolver Resolver => new(Db, new OrganizationDataAuthorityResolver(Db));
        public static async Task<Fixture> CreateAsync()
        {
            var db = new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options);
            var owner = Guid.NewGuid();
            var instance = new OrganizationDataInstance
            {
                OrganizationId = owner, RegistrationIdempotencyKey = Guid.NewGuid(), HostingModel = "Hosted",
                Purpose = "Working", LifecycleState = "Ready", ServerHost = "localhost", DatabaseName = "synthetic",
                StorageBindingKey = "current"
            };
            var current = Binding(owner, "current");
            var historical = Binding(owner, "historical");
            var foreign = Binding(Guid.NewGuid(), "foreign");
            db.AddRange(instance, new OrganizationAuthorityState
            {
                OrganizationId = owner, CurrentInstanceId = instance.Id, AuthorityEpoch = 1, Status = "Stable"
            }, current, historical, foreign);
            await db.SaveChangesAsync();
            return new() { Db = db, Owner = owner, Current = current, Historical = historical, Foreign = foreign };
        }
        private static OrganizationStorageBinding Binding(Guid owner, string key) => new()
        {
            OrganizationId = owner, RegistrationIdempotencyKey = Guid.NewGuid(), BindingKey = key, BindingKind = "Hosted",
            ProviderKind = "Synthetic", AdapterBaseUri = "https://storage.example.test/", RootPrefix = "organizations/" + owner.ToString("N"),
            State = "Validated", AllowedObjectHostsJson = """["storage.example.test"]"""
        };
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private sealed class Backend : IArtifactObjectStorageBackend
    {
        public string ProviderKind => "Synthetic";
        public ResolvedOrganizationStorageBinding? Observed { get; private set; }
        public int BeginCount { get; private set; }
        public Task ValidateBindingAsync(ResolvedOrganizationStorageBinding binding, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ArtifactObjectStorageSession> BeginAsync(ResolvedOrganizationStorageBinding binding, ArtifactObjectStorageSessionRequest request, CancellationToken cancellationToken = default)
        { Observed = binding; BeginCount++; return Task.FromResult(new ArtifactObjectStorageSession("synthetic-session")); }
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ResolvedOrganizationStorageBinding binding, ArtifactObjectStoragePartRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ArtifactStoredObjectInfo> CompleteAsync(ResolvedOrganizationStorageBinding binding, ArtifactObjectStorageCompletionRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AbortAsync(ResolvedOrganizationStorageBinding binding, Guid organizationId, Guid uploadSessionId, string providerSessionId, string storageObjectKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ResolvedOrganizationStorageBinding binding, ArtifactObjectStorageDownloadRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ResolvedOrganizationStorageBinding binding, ArtifactObjectStorageDeleteRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}