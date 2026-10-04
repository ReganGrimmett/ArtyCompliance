using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;

namespace Arty.Api.Services.Storage;

public sealed record ArtifactObjectStorageBindingSession(
    Guid OrganizationId, Guid BindingId, string BindingFingerprint, IArtifactObjectStorage Storage);

public interface IArtifactObjectStorageBindingSessionFactory
{
    Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid organizationId, Guid bindingId,
        string fingerprint, CancellationToken cancellationToken = default);
}

/// <summary>Uses existing provider contracts with one immutable server-resolved registration per operation.</summary>
public sealed class ArtifactObjectStorageBindingSessionFactory(
    OrganizationStorageBindingResolver resolver, IEnumerable<IArtifactObjectStorageBackend> backends)
    : IArtifactObjectStorageBindingSessionFactory
{
    public async Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(
        Guid organizationId, CancellationToken cancellationToken = default) =>
        Open(await resolver.ResolveCurrentAsync(organizationId, cancellationToken), organizationId, null);

    public async Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(
        Guid organizationId, Guid bindingId, string fingerprint, CancellationToken cancellationToken = default) =>
        Open(await resolver.ResolveRegisteredAsync(organizationId, bindingId, cancellationToken), organizationId, fingerprint);

    private ArtifactObjectStorageBindingSession Open(ResolvedOrganizationStorageBinding binding,
        Guid organizationId, string? expectedFingerprint)
    {
        var fingerprint = ArtimationFingerprint.ComputeObject(binding);
        var matches = backends.Where(value => value.ProviderKind == binding.ProviderKind).ToArray();
        if (binding.OrganizationId != organizationId || binding.Id == Guid.Empty || matches.Length != 1 ||
            expectedFingerprint is not null && fingerprint != expectedFingerprint)
            throw new ArtifactObjectStorageUnavailableException("The exact Organization storage registration changed or is unavailable.");
        return new(organizationId, binding.Id, fingerprint, new BoundStorage(
            binding with { AllowedObjectHosts = binding.AllowedObjectHosts.ToArray() }, matches[0]));
    }

    private sealed class BoundStorage(ResolvedOrganizationStorageBinding binding, IArtifactObjectStorageBackend backend)
        : IArtifactObjectStorage
    {
        private void RequireOrganization(Guid organizationId)
        {
            if (organizationId == Guid.Empty || organizationId != binding.OrganizationId)
                throw new ArtifactObjectStorageUnavailableException("Storage operation does not match its pinned Organization.");
        }
        public Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest request, CancellationToken cancellationToken = default)
        { RequireOrganization(request.OrganizationId); return backend.BeginAsync(binding, request, cancellationToken); }
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest request, CancellationToken cancellationToken = default)
        { RequireOrganization(request.OrganizationId); return backend.AuthorizePartAsync(binding, request, cancellationToken); }
        public Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest request, CancellationToken cancellationToken = default)
        { RequireOrganization(request.OrganizationId); return backend.CompleteAsync(binding, request, cancellationToken); }
        public Task AbortAsync(Guid organizationId, Guid uploadSessionId, string providerSessionId, string storageObjectKey, CancellationToken cancellationToken = default)
        { RequireOrganization(organizationId); return backend.AbortAsync(binding, organizationId, uploadSessionId, providerSessionId, storageObjectKey, cancellationToken); }
        public Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ArtifactObjectStorageDownloadRequest request, CancellationToken cancellationToken = default)
        { RequireOrganization(request.OrganizationId); return backend.AuthorizeDownloadAsync(binding, request, cancellationToken); }
        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest request, CancellationToken cancellationToken = default)
        { RequireOrganization(request.OrganizationId); return backend.DeleteAsync(binding, request, cancellationToken); }
    }
}