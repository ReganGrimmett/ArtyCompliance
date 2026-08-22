using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;
using Arty.Application.Deployment;

namespace Arty.Api.Services.Storage;

public sealed class DisabledArtifactObjectStorageBackend
    : IArtifactObjectStorageBackend
{
    public string ProviderKind =>
        ArtifactStorageProviderKinds.Disabled;

    private static ArtifactObjectStorageUnavailableException
        Unavailable()
    {
        return new ArtifactObjectStorageUnavailableException(
            "Artifact object storage is not configured for the authoritative Organization storage binding.");
    }

    public Task ValidateBindingAsync(
        ResolvedOrganizationStorageBinding binding,
        CancellationToken cancellationToken = default) =>
        Task.FromException(
            Unavailable());

    public Task<ArtifactObjectStorageSession>
        BeginAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageSessionRequest request,
            CancellationToken cancellationToken = default) =>
        Task.FromException<ArtifactObjectStorageSession>(
            Unavailable());

    public Task<ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default) =>
        Task.FromException<
            ArtifactObjectStoragePartDestination>(
                Unavailable());

    public Task<ArtifactStoredObjectInfo>
        CompleteAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageCompletionRequest request,
            CancellationToken cancellationToken = default) =>
        Task.FromException<ArtifactStoredObjectInfo>(
            Unavailable());

    public Task AbortAsync(
        ResolvedOrganizationStorageBinding binding,
        Guid organizationId,
        Guid uploadSessionId,
        string providerSessionId,
        string storageObjectKey,
        CancellationToken cancellationToken = default) =>
        Task.FromException(
            Unavailable());

    public Task<ArtifactObjectStorageDownloadAuthorization>
        AuthorizeDownloadAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default) =>
        Task.FromException<
            ArtifactObjectStorageDownloadAuthorization>(
                Unavailable());

    public Task<ArtifactObjectStorageDeleteResult>
        DeleteAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default) =>
        Task.FromException<
            ArtifactObjectStorageDeleteResult>(
                Unavailable());
}