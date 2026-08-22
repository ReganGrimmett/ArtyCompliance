using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;

namespace Arty.Api.Services.Storage;

public sealed class AuthorityAwareArtifactObjectStorage
    : IArtifactObjectStorage
{
    private readonly OrganizationStorageBindingResolver
        _bindingResolver;

    private readonly IReadOnlyList<
        IArtifactObjectStorageBackend>
        _backends;

    public AuthorityAwareArtifactObjectStorage(
        OrganizationStorageBindingResolver bindingResolver,
        IEnumerable<IArtifactObjectStorageBackend> backends)
    {
        _bindingResolver =
            bindingResolver;

        _backends =
            backends.ToArray();
    }

    public async Task<ArtifactObjectStorageSession>
        BeginAsync(
            ArtifactObjectStorageSessionRequest request,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveAsync(
                request.OrganizationId,
                cancellationToken);

        return await resolved.Backend.BeginAsync(
            resolved.Binding,
            request,
            cancellationToken);
    }

    public async Task<ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveAsync(
                request.OrganizationId,
                cancellationToken);

        return await resolved.Backend.AuthorizePartAsync(
            resolved.Binding,
            request,
            cancellationToken);
    }

    public async Task<ArtifactStoredObjectInfo>
        CompleteAsync(
            ArtifactObjectStorageCompletionRequest request,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveAsync(
                request.OrganizationId,
                cancellationToken);

        return await resolved.Backend.CompleteAsync(
            resolved.Binding,
            request,
            cancellationToken);
    }

    public async Task AbortAsync(
        Guid organizationId,
        Guid uploadSessionId,
        string providerSessionId,
        string storageObjectKey,
        CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveAsync(
                organizationId,
                cancellationToken);

        await resolved.Backend.AbortAsync(
            resolved.Binding,
            organizationId,
            uploadSessionId,
            providerSessionId,
            storageObjectKey,
            cancellationToken);
    }

    public async Task<
        ArtifactObjectStorageDownloadAuthorization>
        AuthorizeDownloadAsync(
            ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveAsync(
                request.OrganizationId,
                cancellationToken);

        return await resolved.Backend
            .AuthorizeDownloadAsync(
                resolved.Binding,
                request,
                cancellationToken);
    }

    public async Task<ArtifactObjectStorageDeleteResult>
        DeleteAsync(
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveAsync(
                request.OrganizationId,
                cancellationToken);

        return await resolved.Backend.DeleteAsync(
            resolved.Binding,
            request,
            cancellationToken);
    }

    private async Task<ResolvedBackend>
        ResolveAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var binding =
            await _bindingResolver.ResolveCurrentAsync(
                organizationId,
                cancellationToken);

        var matches =
            _backends
                .Where(
                    backend =>
                        string.Equals(
                            backend.ProviderKind,
                            binding.ProviderKind,
                            StringComparison.Ordinal))
                .ToArray();

        if (matches.Length != 1)
        {
            throw new ArtifactObjectStorageUnavailableException(
                "The authoritative Organization storage provider cannot be resolved uniquely.");
        }

        return new ResolvedBackend(
            binding,
            matches[0]);
    }

    private sealed record ResolvedBackend(
        ResolvedOrganizationStorageBinding Binding,
        IArtifactObjectStorageBackend Backend);
}