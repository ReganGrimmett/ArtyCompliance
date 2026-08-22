using Arty.Application.Artifacts;

namespace Arty.Api.Services.Storage;

public sealed record ResolvedOrganizationStorageBinding(
    Guid Id,
    Guid OrganizationId,
    string BindingKey,
    string BindingKind,
    string ProviderKind,
    string AdapterBaseUri,
    string? CredentialReference,
    IReadOnlyList<string> AllowedObjectHosts,
    string RootPrefix,
    string State);

public interface IArtifactObjectStorageBackend
{
    string ProviderKind { get; }

    Task ValidateBindingAsync(
        ResolvedOrganizationStorageBinding binding,
        CancellationToken cancellationToken = default);

    Task<ArtifactObjectStorageSession> BeginAsync(
        ResolvedOrganizationStorageBinding binding,
        ArtifactObjectStorageSessionRequest request,
        CancellationToken cancellationToken = default);

    Task<ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default);

    Task<ArtifactStoredObjectInfo> CompleteAsync(
        ResolvedOrganizationStorageBinding binding,
        ArtifactObjectStorageCompletionRequest request,
        CancellationToken cancellationToken = default);

    Task AbortAsync(
        ResolvedOrganizationStorageBinding binding,
        Guid organizationId,
        Guid uploadSessionId,
        string providerSessionId,
        string storageObjectKey,
        CancellationToken cancellationToken = default);

    Task<ArtifactObjectStorageDownloadAuthorization>
        AuthorizeDownloadAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default);

    Task<ArtifactObjectStorageDeleteResult>
        DeleteAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default);
}