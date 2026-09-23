using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Administration;

public sealed class ApplicationUserSyncConnectionResolver(
    TenantDbContextResolver databases,
    ComplianceMicrosoftConnectionTenantService connections)
    : IApplicationUserSyncConnectionResolver
{
    public async Task<ComplianceMicrosoftResolvedConnection> ResolveAsync(
        Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        CancellationToken cancellationToken)
    {
        // The authenticated resolver is mandatory here. Trusted maintenance
        // resolution is NOT appropriate for a public administrative endpoint.
        await using var tenant = await databases.CreateAsync(
            targetOrganizationId,
            cancellationToken);

        return await connections.ResolveAsync(
            tenant,
            targetOrganizationId,
            connectionId,
            connectionVersionId,
            cancellationToken);
    }

    public async Task<ComplianceMicrosoftResolvedConnection>
        ResolveForScheduledSynchronizationAsync(
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken)
    {
        // Hosted reconciliation is target-owned maintenance work. It must not
        // fabricate or borrow an interactive administrator security context.
        await using var tenant =
            await databases.CreateForTrustedMaintenanceAsync(
                targetOrganizationId,
                cancellationToken);

        return await connections.ResolveAsync(
            tenant,
            targetOrganizationId,
            connectionId,
            connectionVersionId,
            cancellationToken);
    }
}

public sealed class ApplicationUserSyncPreviewService(
    ArtyDbContext db,
    ApplicationUserDirectoryService directory,
    IApplicationUserSyncConnectionResolver connections,
    ApplicationUserAssignmentReader reader,
    ILogger<ApplicationUserSyncPreviewService> logger)
    : IApplicationUserSyncPreviewService
{
    private const string ScheduledAccessPath = "System";

    private const string ScheduledDesignation =
        "ScheduledEnterpriseApplicationSync";

    public async Task<ApplicationUserSyncPreviewResult> PreviewAsync(
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncPreviewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Public/interactive preview remains management-authorized.
        var issued =
            await directory.RequireManagementAsync(
                target,
                cancellationToken);

        ValidateRequest(request);

        return await PreviewCoreAsync(
            target,
            request,
            issued,
            scheduledExecution: false,
            cancellationToken);
    }

    public async Task<ApplicationUserSyncPreviewResult>
        PreviewScheduledAsync(
            ApplicationUserDirectoryTarget target,
            ApplicationUserSyncPreviewRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(request);

        if (
            target.Id == Guid.Empty ||
            target.Kind != "Organization")
        {
            throw Error(
                400,
                "scheduled_target_invalid",
                "Scheduled synchronization requires an explicit organization target.");
        }

        ValidateRequest(request);

        return await PreviewCoreAsync(
            target,
            request,
            issued: null,
            scheduledExecution: true,
            cancellationToken);
    }

    private async Task<ApplicationUserSyncPreviewResult>
        PreviewCoreAsync(
            ApplicationUserDirectoryTarget target,
            ApplicationUserSyncPreviewRequest request,
            ActiveSecurityContext? issued,
            bool scheduledExecution,
            CancellationToken cancellationToken)
    {
        if (!scheduledExecution && issued is null)
        {
            throw new InvalidOperationException(
                "Interactive Application User preview requires an issued security context.");
        }

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(
            TimeSpan.FromMinutes(2));

        var token =
            timeout.Token;
        OrganizationIdentityProvider? authority =
            null;

        ComplianceMicrosoftResolvedConnection? connection =
            null;

        var tenantId =
            Guid.Empty;

        try
        {
            authority =
                await LoadAuthorityAsync(
                    target.Id,
                    request.IdentityProviderId,
                    token);

            if (
                !Guid.TryParse(
                    authority.ExternalTenantId,
                    out tenantId) ||
                tenantId == Guid.Empty)
            {
                throw Error(
                    409,
                    "authority_invalid",
                    "The identity authority does not have a valid Entra tenant.");
            }

            connection =
                await ResolveConnectionAsync(
                    target.Id,
                    request.ConnectionId,
                    request.ConnectionVersionId,
                    scheduledExecution,
                    token);

            ValidateConnection(
                connection,
                target.Id,
                request,
                tenantId,
                authority.Issuer);

            var execution =
                scheduledExecution
                    ? new ComplianceMicrosoftExecutionContext(
                        target.Id,
                        null,
                        null,
                        ScheduledAccessPath,
                        ScheduledDesignation,
                        null)
                    : new ComplianceMicrosoftExecutionContext(
                        target.Id,
                        issued!.UserId,
                        issued.ActorOrganizationId,
                        issued.AccessPath.ToString(),
                        issued.Designation?.ToString(),
                        issued.AccessGrantId);

            var snapshot =
                await reader.ReadAsync(
                    connection,
                    execution,
                    request.EnterpriseApplicationId,
                    VerifyReaderAuthorityAsync,
                    token);

            // Only disclose canonical identities already belonging to this
            // target. Never join by email/UPN or disclose another target's user ID.
            var objectIds =
                snapshot.Users
                    .Select(
                        user =>
                            user.ObjectId.ToString("D"))
                    .ToArray();

            var existing =
                await db.UserExternalIdentities
                    .AsNoTracking()
                    .Where(
                        identity =>
                            identity.ProviderType ==
                                IdentityProviderType.MicrosoftEntra &&
                            identity.Issuer ==
                                authority.Issuer &&
                            identity.ExternalTenantId != null &&
                            identity.ExternalTenantId.ToLower() ==
                                tenantId.ToString("D") &&
                            identity.ExternalObjectId != null &&
                            objectIds.Contains(
                                identity.ExternalObjectId.ToLower()) &&
                            db.OrganizationMemberships.Any(
                                member =>
                                    member.OrganizationId ==
                                        target.Id &&
                                    member.UserId ==
                                        identity.UserId))
                    .Select(
                        identity =>
                            new
                            {
                                identity.ExternalObjectId,
                                identity.UserId,
                                identity.User.IsActive
                            })
                    .ToArrayAsync(
                        token);

            if (
                existing
                    .GroupBy(
                        identity =>
                            Guid.Parse(
                                identity.ExternalObjectId!))
                    .Any(
                        group =>
                            group.Count() != 1))
            {
                throw Error(
                    409,
                    "canonical_identity_ambiguous",
                    "An external identity has more than one target mapping. No preview was returned.");
            }

            var mappings =
                existing.ToDictionary(
                    identity =>
                        Guid.Parse(
                            identity.ExternalObjectId!),
                    identity =>
                        identity);

            var items =
                snapshot.Users
                    .Select(
                        user =>
                        {
                            var linked =
                                mappings.GetValueOrDefault(
                                    user.ObjectId);

                            return new ApplicationUserSyncPreviewItem(
                                user.ObjectId,
                                user.DisplayName,
                                user.Email,
                                user.UserPrincipalName,
                                user.AccountEnabled,
                                linked is null
                                    ? "NoDirectTargetMembership"
                                    : linked.IsActive
                                        ? "ActiveTargetMember"
                                        : "InactiveTargetMember",
                                linked?.UserId,
                                user.Origins);
                        })
                    .ToArray();

            // Recheck source retirement, identity authority, connection
            // immutability, and interactive context where applicable after
            // remote work. No cached preview can authorize a later write.
            await VerifyDependenciesAsync(
                token);

            await VerifyExecutionContextAsync(
                token);

            logger.LogInformation(
                "Application user assignment preview completed. Target={TargetOrganizationId} Actor={ActorOrganizationId} User={UserId} AccessPath={AccessPath} Grant={AccessGrantId} Application={ApplicationId} Users={UserCount} Pages={PageCount}",
                target.Id,
                execution.ActorOrganizationId,
                execution.RequestedByUserId,
                execution.AccessPath,
                execution.AccessGrantId,
                request.EnterpriseApplicationId,
                items.Length,
                snapshot.PagesRead);

            return new(
                target.Kind,
                target.Id,
                authority.Id,
                snapshot.ApplicationId,
                snapshot.ServicePrincipalId,
                snapshot.ApplicationName,
                snapshot.ApplicationEnabled,
                snapshot.AssignmentRequired,
                connection.ConnectionId,
                connection.ConnectionVersionId,
                snapshot.StartedAtUtc,
                snapshot.CompletedAtUtc,
                snapshot.PagesRead,
                snapshot.IgnoredServicePrincipalAssignments,
                snapshot.IgnoredNonUserGroupMembers,
                items);
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw Error(
                504,
                "timeout",
                "The bounded identity preview timed out. No identities or roles were changed.");
        }

        async Task VerifyReaderAuthorityAsync(
            CancellationToken ct)
        {
            if (scheduledExecution)
            {
                // Hosted work has no interactive administrator whose session
                // can be revalidated. Instead, revalidate the immutable
                // approved target connection and Entra authority around every
                // remote page.
                await VerifyDependenciesAsync(
                    ct);

                return;
            }

            await VerifyExecutionContextAsync(
                ct);
        }

        async Task VerifyExecutionContextAsync(
            CancellationToken ct)
        {
            if (scheduledExecution)
            {
                return;
            }

            var current =
                await directory.RequireManagementAsync(
                    target,
                    ct);

            if (
                current.UserId !=
                    issued!.UserId ||
                current.TargetOrganizationId !=
                    issued.TargetOrganizationId ||
                current.ActorOrganizationId !=
                    issued.ActorOrganizationId ||
                current.AccessPath !=
                    issued.AccessPath ||
                current.Designation !=
                    issued.Designation ||
                current.AccessGrantId !=
                    issued.AccessGrantId ||
                current.AssessmentId !=
                    issued.AssessmentId)
            {
                throw Error(
                    409,
                    "context_changed",
                    "The administrative security context changed during the preview.");
            }
        }

        async Task VerifyDependenciesAsync(
            CancellationToken ct)
        {
            if (
                authority is null ||
                connection is null ||
                tenantId == Guid.Empty)
            {
                throw new InvalidOperationException(
                    "Application User preview dependencies were not initialized.");
            }
            var currentConnection =
                await ResolveConnectionAsync(
                    target.Id,
                    request.ConnectionId,
                    request.ConnectionVersionId,
                    scheduledExecution,
                    ct);

            ValidateConnection(
                currentConnection,
                target.Id,
                request,
                tenantId,
                authority.Issuer);

            if (ConnectionChanged(
                connection,
                currentConnection))
            {
                throw Error(
                    409,
                    "connection_changed",
                    "The connection changed while the preview was being read.");
            }

            var currentAuthority =
                await LoadAuthorityAsync(
                    target.Id,
                    request.IdentityProviderId,
                    ct);

            if (
                currentAuthority.Issuer !=
                    authority.Issuer ||
                currentAuthority.ExternalTenantId !=
                    authority.ExternalTenantId ||
                currentAuthority.UpdatedAtUtc !=
                    authority.UpdatedAtUtc)
            {
                throw Error(
                    409,
                    "authority_changed",
                    "The identity authority changed while the preview was being read.");
            }
        }
    }

    private Task<ComplianceMicrosoftResolvedConnection>
        ResolveConnectionAsync(
            Guid targetId,
            Guid connectionId,
            Guid connectionVersionId,
            bool scheduledExecution,
            CancellationToken cancellationToken) =>
        scheduledExecution
            ? connections.ResolveForScheduledSynchronizationAsync(
                targetId,
                connectionId,
                connectionVersionId,
                cancellationToken)
            : connections.ResolveAsync(
                targetId,
                connectionId,
                connectionVersionId,
                cancellationToken);

    private async Task<OrganizationIdentityProvider>
        LoadAuthorityAsync(
            Guid targetId,
            Guid providerId,
            CancellationToken cancellationToken) =>
        await db.OrganizationIdentityProviders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                provider =>
                    provider.Id ==
                        providerId &&
                    provider.OrganizationId ==
                        targetId &&
                    provider.ProviderType ==
                        IdentityProviderType.MicrosoftEntra &&
                    provider.IsEnabled &&
                    provider.Organization.IsActive,
                cancellationToken)
        ?? throw Error(
            403,
            "authority_denied",
            "The selected Entra identity authority is not enabled for the active target.");

    private static void ValidateRequest(
        ApplicationUserSyncPreviewRequest request)
    {
        if (
            request.IdentityProviderId ==
                Guid.Empty ||
            request.EnterpriseApplicationId ==
                Guid.Empty ||
            request.ConnectionId ==
                Guid.Empty ||
            request.ConnectionVersionId ==
                Guid.Empty)
        {
            throw Error(
                400,
                "identity_required",
                "Choose an identity authority, Enterprise Application, and immutable connection version.");
        }
    }

    private static bool ConnectionChanged(
        ComplianceMicrosoftResolvedConnection expected,
        ComplianceMicrosoftResolvedConnection current) =>
        current.ConnectionFingerprint !=
            expected.ConnectionFingerprint ||
        current.ClientId !=
            expected.ClientId ||
        current.CloudEnvironment !=
            expected.CloudEnvironment ||
        current.CredentialReference !=
            expected.CredentialReference ||
        !current.ApprovedScopes.SequenceEqual(
            expected.ApprovedScopes) ||
        !current.ApprovedHosts.SequenceEqual(
            expected.ApprovedHosts);

    private static void ValidateConnection(
        ComplianceMicrosoftResolvedConnection connection,
        Guid targetId,
        ApplicationUserSyncPreviewRequest request,
        Guid tenantId,
        string issuer)
    {
        var cloud =
            ComplianceMicrosoftRuntimeRules.ResolveCloud(
                connection.CloudEnvironment);

        if (
            connection.TargetOrganizationId !=
                targetId ||
            connection.ConnectionId !=
                request.ConnectionId ||
            connection.ConnectionVersionId !=
                request.ConnectionVersionId ||
            connection.DirectoryTenantId !=
                tenantId ||
            connection.GraphRoot !=
                cloud.GraphRoot ||
            connection.AuthorityRoot !=
                cloud.AuthorityRoot ||
            issuer !=
                $"{cloud.AuthorityRoot.AbsoluteUri.TrimEnd('/')}/{tenantId:D}/v2.0")
        {
            throw Error(
                403,
                "connection_authority_mismatch",
                "The immutable connection does not belong to the selected target and identity authority.");
        }
    }

    private static ApplicationUserDirectoryException Error(
        int status,
        string code,
        string message) =>
        new(
            status,
            "users.sync.preview." + code,
            message);
}