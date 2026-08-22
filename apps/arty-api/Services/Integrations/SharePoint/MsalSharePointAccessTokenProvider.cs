using Arty.Api.Services.Secrets;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Microsoft.Identity.Client;

namespace Arty.Api.Services.Integrations.SharePoint;

public sealed class MsalSharePointAccessTokenProvider
    : ISharePointAccessTokenProvider
{
    private readonly ISecretReferenceResolver
        _secretResolver;

    private readonly ISecurityAuditWriter
        _auditWriter;

    public MsalSharePointAccessTokenProvider(
        ISecretReferenceResolver secretResolver,
        ISecurityAuditWriter auditWriter)
    {
        _secretResolver =
            secretResolver;

        _auditWriter =
            auditWriter;
    }

    public async Task<string> GetAccessTokenAsync(
        SharePointTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        try
        {
            var profile =
                request.Connection.Profile;

            var clientSecret =
                await _secretResolver.ResolveAsync(
                    request.Connection
                        .CredentialReference,
                    cancellationToken);

            var authority =
                $"{profile.AuthorityRoot.AbsoluteUri.TrimEnd('/')}/{profile.DirectoryTenantId:D}";

            var application =
                ConfidentialClientApplicationBuilder
                    .Create(
                        profile.ClientId.ToString(
                            "D"))
                    .WithClientSecret(
                        clientSecret)
                    .WithAuthority(
                        authority)
                    .Build();

            var scope =
                $"{profile.GraphRoot.AbsoluteUri.TrimEnd('/')}/.default";

            var result =
                await application
                    .AcquireTokenForClient(
                        new[]
                        {
                            scope
                        })
                    .ExecuteAsync(
                        cancellationToken);

            SharePointAccessTokenGuard.Validate(
                result.AccessToken,
                profile.DirectoryTenantId);

            await WriteAuditAsync(
                request,
                SecurityAuditOutcomes.Succeeded,
                "SharePoint credential reference was resolved and an app-only Microsoft Graph token was acquired.",
                cancellationToken);

            return result.AccessToken;
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (
            SharePointIntegrationRuntimeException)
        {
            await WriteAuditAsync(
                request,
                SecurityAuditOutcomes.Failed,
                "SharePoint token acquisition failed policy validation.",
                cancellationToken);

            throw;
        }
        catch (
            Exception exception)
            when (
                exception is
                    SecretReferenceResolutionException ||
                exception is
                    MsalException)
        {
            await WriteAuditAsync(
                request,
                SecurityAuditOutcomes.Failed,
                "SharePoint credential resolution or Microsoft token acquisition failed.",
                cancellationToken);

            throw new SharePointIntegrationRuntimeException(
                StatusCodes.Status502BadGateway,
                "sharepoint.token.acquisition_failed",
                "Unable to acquire an authorized Microsoft Graph token for the configured SharePoint connection.");
        }
    }

    private Task WriteAuditAsync(
        SharePointTokenRequest request,
        string outcome,
        string reason,
        CancellationToken cancellationToken)
    {
        var actor =
            request.Actor;

        var profile =
            request.Connection.Profile;

        return _auditWriter.WriteAsync(
            new SecurityAuditWriteRequest(
                EventType:
                    "integration.sharepoint.credential_use",
                Outcome:
                    outcome,
                UserId:
                    actor.UserId.ToString(),
                TargetOrganizationId:
                    actor.TargetOrganizationId,
                ActorOrganizationId:
                    actor.ActorOrganizationId,
                AccessPath:
                    actor.AccessPath.ToString(),
                Designation:
                    actor.Designation?.ToString(),
                AccessGrantId:
                    actor.AccessGrantId,
                Permission:
                    ArtyPermissions.Integration.View,
                Reason:
                    $"{reason} ConnectionId={profile.ConnectionId};ConnectionVersionId={profile.ConnectionVersionId}."),
            cancellationToken);
    }
}