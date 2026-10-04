using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Secrets;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Microsoft.Identity.Client;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class MsalComplianceMicrosoftAccessTokenProvider : IComplianceMicrosoftAccessTokenProvider
{
    private sealed record CachedToken(string AccessToken, DateTimeOffset ExpiresOn);
    private sealed record CacheKey(Guid TargetOrganizationId, Guid ConnectionId, Guid ConnectionVersionId, string Fingerprint);
    private readonly ISecretReferenceResolver _secretResolver;
    private readonly ISecurityAuditWriter _auditWriter;
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;
    private readonly IComplianceMicrosoftTokenAcquirer _tokenAcquirer;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ConcurrentDictionary<CacheKey, CachedToken> _cache = new();

    public MsalComplianceMicrosoftAccessTokenProvider(
        ISecretReferenceResolver secretResolver,
        ISecurityAuditWriter auditWriter,
        IArtimationConnectionExecutionAuthority? connectionAuthority = null,
        IComplianceMicrosoftTokenAcquirer? tokenAcquirer = null)
    {
        _secretResolver = secretResolver ?? throw new ArgumentNullException(nameof(secretResolver));
        _auditWriter = auditWriter ?? throw new ArgumentNullException(nameof(auditWriter));
        _connectionAuthority = connectionAuthority ?? ArtimationConnectionExecutionAuthorityUnavailable.Instance;
        _tokenAcquirer = tokenAcquirer ?? new MsalComplianceMicrosoftTokenAcquirer();
    }

    public async Task<string> GetAccessTokenAsync(
        ComplianceMicrosoftTokenRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Connection);
        ArgumentNullException.ThrowIfNull(request.Execution);
        if (request.Execution.TargetOrganizationId != request.Connection.TargetOrganizationId)
        {
            throw new ComplianceMicrosoftRuntimeException(StatusCodes.Status403Forbidden,
                "compliance.microsoft.execution.target_mismatch",
                "Microsoft connector execution does not match the Target Organization.");
        }

        var auditedRequest = request;
        try
        {
            // Even a usable cache entry cannot bypass the live source/target checks.
            var connection = await ReloadConnectionAsync(request, cancellationToken);
            auditedRequest = request with { Connection = connection };
            var required = ComplianceMicrosoftRuntimeRules.NormalizeRequiredPermissions(connection, request.RequiredPermissions);
            var key = Key(connection);
            if (TryReadCached(key, connection, required, out var cached)) return cached;

            await _gate.WaitAsync(cancellationToken);
            try
            {
                connection = await ReloadConnectionAsync(request, cancellationToken);
                auditedRequest = request with { Connection = connection };
                required = ComplianceMicrosoftRuntimeRules.NormalizeRequiredPermissions(connection, request.RequiredPermissions);
                key = Key(connection);
                if (TryReadCached(key, connection, required, out cached)) return cached;

                var clientSecret = await _secretResolver.ResolveAsync(connection.CredentialReference, cancellationToken);
                // A grant revoked while the resolver awaited I/O cannot authorize network token acquisition.
                connection = await ReloadConnectionAsync(request, cancellationToken);
                auditedRequest = request with { Connection = connection };
                required = ComplianceMicrosoftRuntimeRules.NormalizeRequiredPermissions(connection, request.RequiredPermissions);
                var result = await _tokenAcquirer.AcquireAsync(connection, clientSecret, cancellationToken);

                // Late provider success must not populate the cache or be returned after revocation.
                connection = await ReloadConnectionAsync(request, cancellationToken);
                auditedRequest = request with { Connection = connection };
                required = ComplianceMicrosoftRuntimeRules.NormalizeRequiredPermissions(connection, request.RequiredPermissions);
                ComplianceMicrosoftRuntimeRules.ValidateAccessToken(result.AccessToken, connection, required);
                cancellationToken.ThrowIfCancellationRequested();
                await WriteAuditAsync(auditedRequest, SecurityAuditOutcomes.Succeeded,
                    "Microsoft credential reference was resolved and an app-only Graph token was acquired.", cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                // Auditing can await external persistence too. Revocation during that await
                // must still deny the response and prevent a usable cache entry.
                connection = await ReloadConnectionAsync(request, cancellationToken);
                auditedRequest = request with { Connection = connection };
                required = ComplianceMicrosoftRuntimeRules.NormalizeRequiredPermissions(connection, request.RequiredPermissions);
                ComplianceMicrosoftRuntimeRules.ValidateAccessToken(result.AccessToken, connection, required);
                cancellationToken.ThrowIfCancellationRequested();
                _cache[Key(connection)] = new(result.AccessToken, result.ExpiresOn);
                return result.AccessToken;
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (ComplianceMicrosoftRuntimeException)
        {
            await WriteAuditAsync(auditedRequest, SecurityAuditOutcomes.Failed,
                "Microsoft token acquisition failed runtime policy validation.", cancellationToken);
            throw;
        }
        catch (Exception exception) when (exception is SecretReferenceResolutionException or MsalException or ArgumentException)
        {
            await WriteAuditAsync(auditedRequest, SecurityAuditOutcomes.Failed,
                "Microsoft credential resolution or token acquisition failed.", cancellationToken);
            throw new ComplianceMicrosoftRuntimeException(StatusCodes.Status502BadGateway,
                "compliance.microsoft.token.acquisition_failed",
                "Unable to acquire an authorized Microsoft Graph token for the configured connection.");
        }
    }

    private async Task<ComplianceMicrosoftResolvedConnection> ReloadConnectionAsync(
        ComplianceMicrosoftTokenRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var state = await _connectionAuthority.ReloadAsync(request.Execution.TargetOrganizationId,
                request.Connection.ConnectionId, request.Connection.ConnectionVersionId,
                request.Connection.ConnectionFingerprint, cancellationToken);
            return ComplianceMicrosoftConnectionTenantService.FromRuntime(state);
        }
        catch (ArtimationConnectionAuthorityUnavailableException)
        {
            throw new ComplianceMicrosoftRuntimeException(StatusCodes.Status503ServiceUnavailable,
                "compliance.microsoft.connection.authority_unavailable",
                "Approved Microsoft Connection source authority is unavailable.");
        }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException)
        {
            throw new ComplianceMicrosoftRuntimeException(StatusCodes.Status409Conflict,
                "compliance.microsoft.connection.not_executable",
                "Configured Microsoft Artimation Connection and source authority are no longer executable for the Target Organization.");
        }
    }

    private static CacheKey Key(ComplianceMicrosoftResolvedConnection connection) => new(
        connection.TargetOrganizationId, connection.ConnectionId, connection.ConnectionVersionId, connection.ConnectionFingerprint);

    private bool TryReadCached(CacheKey key, ComplianceMicrosoftResolvedConnection connection,
        IReadOnlyCollection<string> required, out string token)
    {
        token = string.Empty;
        if (!_cache.TryGetValue(key, out var cached) || cached.ExpiresOn <= DateTimeOffset.UtcNow.AddMinutes(5)) return false;
        ComplianceMicrosoftRuntimeRules.ValidateAccessToken(cached.AccessToken, connection, required);
        token = cached.AccessToken;
        return true;
    }

    private Task WriteAuditAsync(ComplianceMicrosoftTokenRequest request, string outcome,
        string reason, CancellationToken cancellationToken)
    {
        var execution = request.Execution;
        var connection = request.Connection;
        return _auditWriter.WriteAsync(new SecurityAuditWriteRequest(
            EventType: "compliance.operations.microsoft.credential_use",
            Outcome: outcome,
            UserId: execution.RequestedByUserId?.ToString(),
            TargetOrganizationId: execution.TargetOrganizationId,
            ActorOrganizationId: execution.ActorOrganizationId,
            AccessPath: execution.AccessPath,
            Designation: execution.Designation,
            AccessGrantId: execution.AccessGrantId,
            Permission: ArtyPermissions.ComplianceOperations.Sources.Sync,
            Reason: $"{reason} ConnectionId={connection.ConnectionId};ConnectionVersionId={connection.ConnectionVersionId}."), cancellationToken);
    }
}