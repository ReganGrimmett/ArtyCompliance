using Arty.Application.Artifacts;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class ArtifactObjectStorageUnavailableException
    : Exception
{
    public ArtifactObjectStorageUnavailableException(
        string message)
        : base(message)
    {
    }
}

/*
 * Safe default. Hosted/self-hosted deployments must
 * explicitly register a provider implementation.
 */
public sealed class DisabledArtifactObjectStorage
    : IArtifactObjectStorage
{
    private static ArtifactObjectStorageUnavailableException
        Unavailable()
    {
        return new ArtifactObjectStorageUnavailableException(
            "Artifact object storage is not configured.");
    }

    public Task<ArtifactObjectStorageSession>
        BeginAsync(
            ArtifactObjectStorageSessionRequest request,
            CancellationToken cancellationToken = default)
    {
        throw Unavailable();
    }

    public Task<ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default)
    {
        throw Unavailable();
    }

    public Task<ArtifactStoredObjectInfo>
        CompleteAsync(
            ArtifactObjectStorageCompletionRequest request,
            CancellationToken cancellationToken = default)
    {
        throw Unavailable();
    }

    public Task AbortAsync(
        Guid organizationId,
        Guid uploadSessionId,
        string providerSessionId,
        string storageObjectKey,
        CancellationToken cancellationToken = default)
    {
        throw Unavailable();
    }

    public Task<
        ArtifactObjectStorageDownloadAuthorization>
        AuthorizeDownloadAsync(
            ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default)
    {
        throw Unavailable();
    }
    public Task<ArtifactObjectStorageDeleteResult>
        DeleteAsync(
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default)
    {
        throw Unavailable();
    }}
