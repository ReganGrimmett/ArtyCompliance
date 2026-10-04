using System.Net.Http.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Deployment;
using Arty.Api.Services.Secrets;
using Arty.Application.Artifacts;
using Arty.Application.Deployment;

namespace Arty.Api.Services.Storage;

public sealed record StorageAdapterHealthResponse(
    string ProtocolVersion,
    string ProviderKind);

public sealed class RemoteArtifactObjectStorageBackend
    : IArtifactObjectStorageBackend
{
    private const string CredentialHeader =
        "X-Arty-Storage-Adapter-Key";

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly ISecretReferenceResolver
        _secretResolver;

    private readonly DeploymentRuntimeProfile
        _deploymentProfile;

    public RemoteArtifactObjectStorageBackend(
        IHttpClientFactory httpClientFactory,
        ISecretReferenceResolver secretResolver,
        DeploymentRuntimeProfile deploymentProfile)
    {
        _httpClientFactory =
            httpClientFactory;

        _secretResolver =
            secretResolver;

        _deploymentProfile =
            deploymentProfile;
    }

    public string ProviderKind =>
        ArtifactStorageProviderKinds.RemoteAdapter;

    public async Task ValidateBindingAsync(
        ResolvedOrganizationStorageBinding binding,
        CancellationToken cancellationToken = default)
    {
        EnsureBinding(
            binding);

        var health =
            await SendAsync<
                StorageAdapterHealthResponse>(
                    binding,
                    HttpMethod.Get,
                    "v1/health",
                    null,
                    cancellationToken);

        if (
            health is null ||
            !string.Equals(
                health.ProtocolVersion,
                Step182StorageAdapterProtocol.Version,
                StringComparison.Ordinal) ||
            !string.Equals(
                health.ProviderKind,
                ProviderKind,
                StringComparison.Ordinal))
        {
            throw Unavailable(
                "Storage adapter protocol validation failed.");
        }
    }

    public async Task<ArtifactObjectStorageSession>
        BeginAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageSessionRequest request,
            CancellationToken cancellationToken = default)
    {
        ValidateOrganization(
            binding,
            request.OrganizationId);

        var response =
            await SendAsync<
                ArtifactObjectStorageSession>(
                    binding,
                    HttpMethod.Post,
                    "v1/sessions/begin",
                    request,
                    cancellationToken);

        if (
            response is null ||
            string.IsNullOrWhiteSpace(
                response.ProviderSessionId))
        {
            throw Unavailable(
                "Storage adapter returned an invalid upload session.");
        }

        return response;
    }

    public async Task<ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default)
    {
        ValidateOrganization(
            binding,
            request.OrganizationId);

        var response =
            await SendAsync<
                ArtifactObjectStoragePartDestination>(
                    binding,
                    HttpMethod.Post,
                    "v1/sessions/authorize-part",
                    request,
                    cancellationToken)
            ?? throw Unavailable(
                "Storage adapter returned no part authorization.");

        ValidateAuthorization(
            binding,
            response.UploadUri,
            response.ExpiresAtUtc,
            response.RequiredHeaders);

        if (request.MaximumExpiresAtUtc is DateTime maximum &&
            (maximum.Kind != DateTimeKind.Utc || maximum <= DateTime.UtcNow || response.ExpiresAtUtc > maximum))
            throw Unavailable("Storage adapter returned a part capability outside its requested deadline.");

        return response;
    }

    public async Task<ArtifactStoredObjectInfo>
        CompleteAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageCompletionRequest request,
            CancellationToken cancellationToken = default)
    {
        ValidateOrganization(
            binding,
            request.OrganizationId);

        var response =
            await SendAsync<ArtifactStoredObjectInfo>(
                binding,
                HttpMethod.Post,
                "v1/sessions/complete",
                request,
                cancellationToken)
            ?? throw Unavailable(
                "Storage adapter returned no completion result.");

        if (
            !string.Equals(
                response.StorageObjectKey,
                request.StorageObjectKey,
                StringComparison.Ordinal) ||
            response.Bytes < 0 ||
            string.IsNullOrWhiteSpace(
                response.Sha256))
        {
            throw Unavailable(
                "Storage adapter returned inconsistent completion metadata.");
        }

        return response;
    }

    public async Task AbortAsync(
        ResolvedOrganizationStorageBinding binding,
        Guid organizationId,
        Guid uploadSessionId,
        string providerSessionId,
        string storageObjectKey,
        CancellationToken cancellationToken = default)
    {
        ValidateOrganization(
            binding,
            organizationId);

        _ =
            await SendAsync<object>(
                binding,
                HttpMethod.Post,
                "v1/sessions/abort",
                new
                {
                    OrganizationId =
                        organizationId,

                    UploadSessionId =
                        uploadSessionId,

                    ProviderSessionId =
                        providerSessionId,

                    StorageObjectKey =
                        storageObjectKey
                },
                cancellationToken,
                allowEmptyResponse:
                    true);
    }

    public async Task<
        ArtifactObjectStorageDownloadAuthorization>
        AuthorizeDownloadAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default)
    {
        ValidateOrganization(
            binding,
            request.OrganizationId);

        var response =
            await SendAsync<
                ArtifactObjectStorageDownloadAuthorization>(
                    binding,
                    HttpMethod.Post,
                    "v1/downloads/authorize",
                    request,
                    cancellationToken)
            ?? throw Unavailable(
                "Storage adapter returned no download authorization.");

        ValidateAuthorization(
            binding,
            response.DownloadUri,
            response.ExpiresAtUtc,
            response.RequiredHeaders);

        return response;
    }

    public async Task<ArtifactObjectStorageDeleteResult>
        DeleteAsync(
            ResolvedOrganizationStorageBinding binding,
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default)
    {
        ValidateOrganization(
            binding,
            request.OrganizationId);

        var response =
            await SendAsync<
                ArtifactObjectStorageDeleteResult>(
                    binding,
                    HttpMethod.Post,
                    "v1/objects/delete",
                    request,
                    cancellationToken)
            ?? throw Unavailable(
                "Storage adapter returned no delete result.");

        if (
            !string.Equals(
                response.StorageObjectKey,
                request.StorageObjectKey,
                StringComparison.Ordinal))
        {
            throw Unavailable(
                "Storage adapter returned an inconsistent delete result.");
        }

        return response;
    }

    private async Task<T?> SendAsync<T>(
        ResolvedOrganizationStorageBinding binding,
        HttpMethod method,
        string relativeUri,
        object? payload,
        CancellationToken cancellationToken,
        bool allowEmptyResponse = false)
    {
        EnsureBinding(
            binding);

        string secret;

        try
        {
            secret =
                await _secretResolver.ResolveAsync(
                    binding.CredentialReference!,
                    cancellationToken);
        }
        catch (
            SecretReferenceResolutionException)
        {
            throw Unavailable(
                "Storage adapter credential is unavailable.");
        }

        var baseUri =
            new Uri(
                binding.AdapterBaseUri,
                UriKind.Absolute);

        if (
            !_deploymentProfile
                .IsStorageAdapterHostAllowed(
                    baseUri.Host))
        {
            throw Unavailable(
                "Storage adapter host is not allowed by the deployment configuration.");
        }

        var destination =
            new Uri(
                baseUri,
                relativeUri);

        using var request =
            new HttpRequestMessage(
                method,
                destination);

        request.Headers.TryAddWithoutValidation(
            CredentialHeader,
            secret);

        request.Headers.TryAddWithoutValidation(
            "X-Arty-Storage-Protocol",
            Step182StorageAdapterProtocol.Version);

        request.Headers.TryAddWithoutValidation(
            "X-Arty-Organization-Id",
            binding.OrganizationId.ToString("D"));

        if (payload is not null)
        {
            request.Content =
                JsonContent.Create(
                    payload);
        }

        var client =
            _httpClientFactory.CreateClient(
                "ArtyStorageAdapter");

        HttpResponseMessage response;

        try
        {
            response =
                await client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);
        }
        catch (
            OperationCanceledException)
            when (
                !cancellationToken
                    .IsCancellationRequested)
        {
            throw Unavailable(
                "Storage adapter request timed out.");
        }
        catch (HttpRequestException)
        {
            throw Unavailable(
                "Storage adapter request failed.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw Unavailable(
                    "Storage adapter rejected the request.");
            }

            if (
                allowEmptyResponse &&
                response.Content.Headers.ContentLength ==
                    0)
            {
                return default;
            }

            try
            {
                return await response.Content
                    .ReadFromJsonAsync<T>(
                        cancellationToken:
                            cancellationToken);
            }
            catch
            {
                throw Unavailable(
                    "Storage adapter returned an invalid response.");
            }
        }
    }

    private void EnsureBinding(
        ResolvedOrganizationStorageBinding binding)
    {
        if (
            !string.Equals(
                binding.ProviderKind,
                ProviderKind,
                StringComparison.Ordinal) ||
            !string.Equals(
                binding.State,
                OrganizationStorageBindingStates.Validated,
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(
                binding.CredentialReference))
        {
            throw Unavailable(
                "Storage adapter binding is not executable.");
        }

        var baseUri =
            Step182DeploymentRules
                .RequireAdapterBaseUri(
                    binding.AdapterBaseUri);

        var uri =
            new Uri(
                baseUri,
                UriKind.Absolute);

        if (
            !_deploymentProfile
                .IsStorageAdapterHostAllowed(
                    uri.Host))
        {
            throw Unavailable(
                "Storage adapter host is not permitted by this Arty deployment.");
        }
    }

    private static void ValidateOrganization(
        ResolvedOrganizationStorageBinding binding,
        Guid organizationId)
    {
        if (
            organizationId == Guid.Empty ||
            binding.OrganizationId !=
                organizationId)
        {
            throw Unavailable(
                "Storage operation does not match the authoritative Target Organization.");
        }
    }

    private static void ValidateAuthorization(
        ResolvedOrganizationStorageBinding binding,
        string uri,
        DateTime expiresAtUtc,
        IReadOnlyDictionary<string, string> headers)
    {
        _ =
            Step182DeploymentRules
                .ValidateObjectAuthorizationUri(
                    uri,
                    binding.AllowedObjectHosts);

        Step182DeploymentRules
            .ValidateReturnedHeaders(
                headers);

        var now =
            DateTime.UtcNow;

        if (
            expiresAtUtc <= now ||
            expiresAtUtc >
                now.AddHours(24))
        {
            throw Unavailable(
                "Storage adapter authorization expiration is invalid.");
        }
    }

    private static ArtifactObjectStorageUnavailableException
        Unavailable(
            string message)
    {
        return new ArtifactObjectStorageUnavailableException(
            message);
    }
}