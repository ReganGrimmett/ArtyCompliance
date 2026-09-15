using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Arty.Api.Services.Secrets;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Microsoft.Identity.Client;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class MsalComplianceMicrosoftAccessTokenProvider
    : IComplianceMicrosoftAccessTokenProvider
{
    private sealed record CachedToken(
        string AccessToken,
        DateTimeOffset ExpiresOn);

    private readonly ISecretReferenceResolver
        _secretResolver;

    private readonly ISecurityAuditWriter
        _auditWriter;

    private readonly SemaphoreSlim
        _gate =
            new(1, 1);

    private readonly ConcurrentDictionary<Guid, CachedToken>
        _cache =
            new();

    public MsalComplianceMicrosoftAccessTokenProvider(
        ISecretReferenceResolver secretResolver,
        ISecurityAuditWriter auditWriter)
    {
        _secretResolver =
            secretResolver ??
            throw new ArgumentNullException(
                nameof(secretResolver));

        _auditWriter =
            auditWriter ??
            throw new ArgumentNullException(
                nameof(auditWriter));
    }

    public async Task<string> GetAccessTokenAsync(
        ComplianceMicrosoftTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        if (
            request.Execution.TargetOrganizationId !=
                request.Connection.TargetOrganizationId)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status403Forbidden,
                "compliance.microsoft.execution.target_mismatch",
                "Microsoft connector execution does not match the Target Organization.");
        }

        var required =
            ComplianceMicrosoftRuntimeRules
                .NormalizeRequiredPermissions(
                    request.Connection,
                    request.RequiredPermissions);

        try
        {
            if (
                _cache.TryGetValue(
                    request.Connection.ConnectionVersionId,
                    out var cached) &&
                cached.ExpiresOn >
                    DateTimeOffset.UtcNow
                        .AddMinutes(5))
            {
                ComplianceMicrosoftRuntimeRules
                    .ValidateAccessToken(
                        cached.AccessToken,
                        request.Connection,
                        required);

                return cached.AccessToken;
            }

            await _gate.WaitAsync(
                cancellationToken);

            try
            {
                if (
                    _cache.TryGetValue(
                        request.Connection.ConnectionVersionId,
                        out cached) &&
                    cached.ExpiresOn >
                        DateTimeOffset.UtcNow
                            .AddMinutes(5))
                {
                    ComplianceMicrosoftRuntimeRules
                        .ValidateAccessToken(
                            cached.AccessToken,
                            request.Connection,
                            required);

                    return cached.AccessToken;
                }

                var clientSecret =
                    await _secretResolver.ResolveAsync(
                        request.Connection
                            .CredentialReference,
                        cancellationToken);

                var authority =
                    $"{request.Connection.AuthorityRoot.AbsoluteUri.TrimEnd('/')}/{request.Connection.DirectoryTenantId:D}";

                var application =
                    ConfidentialClientApplicationBuilder
                        .Create(
                            request.Connection.ClientId
                                .ToString("D"))
                        .WithClientSecret(
                            clientSecret)
                        .WithAuthority(
                            authority)
                        .Build();

                var scope =
                    $"{request.Connection.GraphRoot.AbsoluteUri.TrimEnd('/')}/.default";

                var result =
                    await application
                        .AcquireTokenForClient(
                            new[]
                            {
                                scope
                            })
                        .ExecuteAsync(
                            cancellationToken);

                ComplianceMicrosoftRuntimeRules
                    .ValidateAccessToken(
                        result.AccessToken,
                        request.Connection,
                        required);

                _cache[
                    request.Connection
                        .ConnectionVersionId] =
                    new(
                        result.AccessToken,
                        result.ExpiresOn);

                await WriteAuditAsync(
                    request,
                    SecurityAuditOutcomes.Succeeded,
                    "Microsoft credential reference was resolved and an app-only Graph token was acquired.",
                    cancellationToken);

                return result.AccessToken;
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (ComplianceMicrosoftRuntimeException)
        {
            await WriteAuditAsync(
                request,
                SecurityAuditOutcomes.Failed,
                "Microsoft token acquisition failed runtime policy validation.",
                cancellationToken);

            throw;
        }
        catch (
            Exception exception)
            when (
                exception is
                    SecretReferenceResolutionException ||
                exception is
                    MsalException ||
                exception is
                    ArgumentException)
        {
            await WriteAuditAsync(
                request,
                SecurityAuditOutcomes.Failed,
                "Microsoft credential resolution or token acquisition failed.",
                cancellationToken);

            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.token.acquisition_failed",
                "Unable to acquire an authorized Microsoft Graph token for the configured connection.");
        }
    }

    private Task WriteAuditAsync(
        ComplianceMicrosoftTokenRequest request,
        string outcome,
        string reason,
        CancellationToken cancellationToken)
    {
        var execution =
            request.Execution;

        var connection =
            request.Connection;

        return _auditWriter.WriteAsync(
            new SecurityAuditWriteRequest(
                EventType:
                    "compliance.operations.microsoft.credential_use",

                Outcome:
                    outcome,

                UserId:
                    execution.RequestedByUserId?
                        .ToString(),

                TargetOrganizationId:
                    execution.TargetOrganizationId,

                ActorOrganizationId:
                    execution.ActorOrganizationId,

                AccessPath:
                    execution.AccessPath,

                Designation:
                    execution.Designation,

                AccessGrantId:
                    execution.AccessGrantId,

                Permission:
                    ArtyPermissions
                        .ComplianceOperations
                        .Sources
                        .Sync,

                Reason:
                    $"{reason} ConnectionId={connection.ConnectionId};ConnectionVersionId={connection.ConnectionVersionId};DirectoryTenantId={connection.DirectoryTenantId}."),
            cancellationToken);
    }
}