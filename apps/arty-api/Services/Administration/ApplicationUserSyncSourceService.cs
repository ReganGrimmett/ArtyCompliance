using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services.Administration;

/// <summary>
/// Approves an immutable source configuration. The server performs its own
/// assignment preview; a client-supplied preview cannot authorize persistence.
/// This service never creates identities, memberships, or role assignments.
/// </summary>
public sealed class ApplicationUserSyncSourceService(
    ArtyDbContext db,
    ApplicationUserDirectoryService directory,
    IApplicationUserSyncPreviewService previews,
    IApplicationUserSyncConnectionResolver connections)
{    private static readonly Guid StandardUserRoleId =
        Guid.Parse(
            "55555555-5555-5555-5555-555555555555");

    public async Task<ApplicationUserSyncSourcesResult> ListAsync(
        ApplicationUserDirectoryTarget target, int page = 1, int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        if (page is < 1 or > 100000 || pageSize is < 1 or > 100)
            throw Error(400, "query_invalid", "Use a valid page and a page size between 1 and 100.");

        var query = db.ApplicationUserSyncSources.AsNoTracking()
            .Where(value => value.TargetOrganizationId == target.Id);
        var total = await query.CountAsync(cancellationToken);
        var roots = await query.OrderBy(value => value.Id).Skip((page - 1) * pageSize)
            .Take(pageSize).ToArrayAsync(cancellationToken);
        var ids = roots.Select(value => value.Id).ToArray();
        // Join the current pointer rather than loading every historical version.
        var versions = await (
            from version in db.ApplicationUserSyncSourceVersions.AsNoTracking()
            join source in query on version.SourceId equals source.Id
            where ids.Contains(source.Id) && version.TargetOrganizationId == target.Id &&
                version.VersionNumber == source.CurrentVersionNumber
            select version).ToArrayAsync(cancellationToken);
        var items = roots.Select(root => Project(target, root,
            versions.SingleOrDefault(value => value.SourceId == root.Id)
                ?? throw Corrupt())).ToArray();
        await VerifySameAsync(target, issued, cancellationToken);
        return new(target.Kind, target.Id, page, pageSize, total, items);
    }

    public async Task<ApplicationUserSyncSourceResult> GetAsync(
        ApplicationUserDirectoryTarget target, Guid sourceId,
        CancellationToken cancellationToken = default)
    {
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        var source = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
        var version = await CurrentVersionAsync(source, cancellationToken);
        await VerifySameAsync(target, issued, cancellationToken);
        return Project(target, source, version);
    }

    public async Task<ApplicationUserSyncSourceHistoryResult> HistoryAsync(
        ApplicationUserDirectoryTarget target, Guid sourceId, int? beforeVersion = null, int take = 25,
        CancellationToken cancellationToken = default)
    {
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        if (beforeVersion is <= 0 || take is < 1 or > 100)
            throw Error(400, "query_invalid", "The version cursor and page size are invalid.");
        _ = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
        var query = db.ApplicationUserSyncSourceVersions.AsNoTracking()
            .Where(value => value.TargetOrganizationId == target.Id && value.SourceId == sourceId);
        if (beforeVersion.HasValue)
            query = query.Where(value => value.VersionNumber < beforeVersion.Value);
        var rows = await query.OrderByDescending(value => value.VersionNumber)
            .Take(take + 1).ToArrayAsync(cancellationToken);
        var selected = rows.Take(take).ToArray();
        await VerifySameAsync(target, issued, cancellationToken);
        return new(target.Kind, target.Id, sourceId, selected.Select(ProjectVersion).ToArray(),
            rows.Length > take ? selected[^1].VersionNumber : null);
    }

    public async Task<ApplicationUserSyncSourceChangeResult> ApproveAsync(
        ApplicationUserDirectoryTarget target, Guid sourceId,
        ApproveApplicationUserSyncSourceRequest request,
        CancellationToken cancellationToken = default)
    {
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        ArgumentNullException.ThrowIfNull(request);
        ValidateId(sourceId);
        if (request.IdempotencyKey == Guid.Empty || request.ExpectedConcurrencyToken == Guid.Empty ||
            request.IdentityProviderId == Guid.Empty || request.EnterpriseApplicationId == Guid.Empty ||
            request.ConnectionId == Guid.Empty || request.ConnectionVersionId == Guid.Empty ||
            request.InitialRoleId == Guid.Empty)
            throw Error(400, "identity_invalid", "Choose complete source, connection, role, and operation identities.");
        var reason = NormalizeReason(request.Reason);
        var fingerprint = Fingerprint(new { Operation = "Approve", target.Kind, target.Id, SourceId = sourceId,
            Request = request with { Reason = reason } });
        var replay = await ReplayAsync(target, sourceId, request.IdempotencyKey, fingerprint, issued, cancellationToken);
        if (replay is not null) return replay;
        RequireCleanUnitOfWork();

        var original = await db.ApplicationUserSyncSources.AsNoTracking()
            .SingleOrDefaultAsync(value => value.Id == sourceId &&
                value.TargetOrganizationId == target.Id, cancellationToken);
        ValidateExpected(original, request.ExpectedConcurrencyToken);
        if (original is not null && (original.IdentityProviderId != request.IdentityProviderId ||
            original.EnterpriseApplicationId != request.EnterpriseApplicationId))
            throw Error(409, "source_identity_immutable", "An existing source cannot be reassigned to another identity authority or application.");
        if (original is null && await db.ApplicationUserSyncSources.AsNoTracking().AnyAsync(
            value => value.TargetOrganizationId == target.Id &&
                value.IdentityProviderId == request.IdentityProviderId &&
                value.EnterpriseApplicationId == request.EnterpriseApplicationId, cancellationToken))
            throw Error(409, "source_exists", "This target authority and application already have an approved source.");

        var authority = await AuthorityAsync(target.Id, request.IdentityProviderId, cancellationToken);
        var role = await RoleAsync(target, issued, request.InitialRoleId, cancellationToken);
        var selected = new ApplicationUserSyncPreviewRequest(request.IdentityProviderId,
            request.EnterpriseApplicationId, request.ConnectionId, request.ConnectionVersionId);
        var firstConnection = await connections.ResolveAsync(target.Id, request.ConnectionId,
            request.ConnectionVersionId, cancellationToken);
        ValidateConnection(firstConnection, target, selected, authority);

        // No transaction/row lock is held while Graph pages are being retrieved.
        var preview = await previews.PreviewAsync(target, selected, cancellationToken);
        ValidatePreview(preview, target, selected);

        var current = await VerifySameAsync(target, issued, cancellationToken);
        var lastAuthority = await AuthorityAsync(target.Id, request.IdentityProviderId, cancellationToken);
        if (lastAuthority.Issuer != authority.Issuer ||
            lastAuthority.ExternalTenantId != authority.ExternalTenantId ||
            lastAuthority.UpdatedAtUtc != authority.UpdatedAtUtc)
            throw Error(409, "authority_changed", "The identity authority changed during approval.");
        var lastRole = await RoleAsync(target, current, request.InitialRoleId, cancellationToken);
        if (lastRole.Fingerprint != role.Fingerprint)
            throw Error(409, "role_changed", "The selected Arty role changed during approval.");
        var lastConnection = await connections.ResolveAsync(target.Id, request.ConnectionId,
            request.ConnectionVersionId, cancellationToken);
        ValidateConnection(lastConnection, target, selected, lastAuthority);
        if (ConnectionStamp(lastConnection) != ConnectionStamp(firstConnection))
            throw Error(409, "connection_changed", "The connection changed during approval.");

        // Refuse a stale update that raced the external preview. Never merge it silently.
        replay = await ReplayAsync(target, sourceId, request.IdempotencyKey, fingerprint, issued, cancellationToken);
        if (replay is not null) return replay;
        var latest = await db.ApplicationUserSyncSources.AsNoTracking()
            .SingleOrDefaultAsync(value => value.Id == sourceId &&
                value.TargetOrganizationId == target.Id, cancellationToken);
        ValidateExpected(latest, request.ExpectedConcurrencyToken);
        var now = DateTime.UtcNow;
        var root = latest ?? new ApplicationUserSyncSource {
            Id = sourceId, TargetOrganizationId = target.Id,
            IdentityProviderId = request.IdentityProviderId,
            EnterpriseApplicationId = request.EnterpriseApplicationId,
            CreatedAtUtc = now
        };
        var version = new ApplicationUserSyncSourceVersion {
            SourceId = sourceId, TargetOrganizationId = target.Id,
            VersionNumber = checked(root.CurrentVersionNumber + 1),
            IdempotencyKey = request.IdempotencyKey, RequestFingerprint = fingerprint,
            IsEnabled = true,
            ConnectionId = lastConnection.ConnectionId,
            ConnectionVersionId = lastConnection.ConnectionVersionId,
            ConnectionFingerprint = lastConnection.ConnectionFingerprint,
            DirectoryTenantId = lastConnection.DirectoryTenantId, AuthorityIssuer = authority.Issuer,
            ServicePrincipalId = preview.ServicePrincipalId, ApplicationName = preview.ApplicationName,
            AssignmentRequired = preview.AssignmentRequired,
            InitialRoleId = request.InitialRoleId, InitialRoleName = lastRole.Name,
            RolePermissionsFingerprint = lastRole.Fingerprint,
            AssignmentPreviewCompletedAtUtc = preview.CompletedAtUtc,
            Reason = reason, CreatedAtUtc = now
        };
        await VerifySameAsync(target, issued, cancellationToken);
        return await PersistAsync(target, root, version, issued, latest is null,
            "users.sync-source.approved", cancellationToken);
    }

    public async Task<ApplicationUserSyncSourceChangeResult> DisableAsync(
        ApplicationUserDirectoryTarget target, Guid sourceId, DisableApplicationUserSyncSourceRequest request,
        CancellationToken cancellationToken = default)
    {
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        ArgumentNullException.ThrowIfNull(request);
        ValidateId(sourceId);
        if (request.IdempotencyKey == Guid.Empty || request.ExpectedConcurrencyToken == Guid.Empty)
            throw Error(400, "identity_invalid", "A concurrency token and operation identity are required.");
        var reason = NormalizeReason(request.Reason);
        var fingerprint = Fingerprint(new { Operation = "Disable", target.Kind, target.Id, SourceId = sourceId,
            Request = request with { Reason = reason } });
        var replay = await ReplayAsync(target, sourceId, request.IdempotencyKey, fingerprint, issued, cancellationToken);
        if (replay is not null) return replay;
        RequireCleanUnitOfWork();
        var source = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
        ValidateExpected(source, request.ExpectedConcurrencyToken);
        var previous = await CurrentVersionAsync(source, cancellationToken);
        if (!previous.IsEnabled)
            throw Error(409, "already_disabled", "The source is already disabled. Refresh its configuration.");

        // Local disable must remain available when the provider or credentials are broken.
        // It is a new version, not an edit to the original approved configuration.
        var version = new ApplicationUserSyncSourceVersion {
            SourceId = sourceId, TargetOrganizationId = target.Id,
            VersionNumber = checked(source.CurrentVersionNumber + 1),
            IdempotencyKey = request.IdempotencyKey, RequestFingerprint = fingerprint,
            IsEnabled = false, ConnectionId = previous.ConnectionId,
            ConnectionVersionId = previous.ConnectionVersionId,
            ConnectionFingerprint = previous.ConnectionFingerprint,
            DirectoryTenantId = previous.DirectoryTenantId, AuthorityIssuer = previous.AuthorityIssuer,
            ServicePrincipalId = previous.ServicePrincipalId, ApplicationName = previous.ApplicationName,
            AssignmentRequired = previous.AssignmentRequired,
            InitialRoleId = previous.InitialRoleId, InitialRoleName = previous.InitialRoleName,
            RolePermissionsFingerprint = previous.RolePermissionsFingerprint,
            AssignmentPreviewCompletedAtUtc = previous.AssignmentPreviewCompletedAtUtc,
            Reason = reason, CreatedAtUtc = DateTime.UtcNow
        };
        await VerifySameAsync(target, issued, cancellationToken);
        return await PersistAsync(target, source, version, issued, false,
            "users.sync-source.disabled", cancellationToken);
    }

    private async Task<ApplicationUserSyncSourceChangeResult> PersistAsync(
        ApplicationUserDirectoryTarget target, ApplicationUserSyncSource source,
        ApplicationUserSyncSourceVersion version, ActiveSecurityContext current, bool create,
        string eventType, CancellationToken cancellationToken)
    {
        RequireCleanUnitOfWork();
        version.ApprovedByUserId = current.UserId;
        version.ActorOrganizationId = current.ActorOrganizationId;
        version.AccessPath = current.AccessPath.ToString();
        version.Designation = current.Designation?.ToString();
        version.AccessGrantId = current.AccessGrantId;
        if (create) db.ApplicationUserSyncSources.Add(source);
        else db.ApplicationUserSyncSources.Attach(source);
        source.CurrentVersionNumber = version.VersionNumber;
        source.ConcurrencyToken = Guid.NewGuid();
        source.UpdatedAtUtc = version.CreatedAtUtc;
        db.ApplicationUserSyncSourceVersions.Add(version);
        var audit = new SecurityAuditEvent {
            EventType = eventType, Outcome = SecurityAuditOutcomes.Succeeded,
            UserId = current.UserId.ToString(), TargetOrganizationId = target.Id,
            ActorOrganizationId = current.ActorOrganizationId,
            AccessPath = current.AccessPath.ToString(), Designation = current.Designation?.ToString(),
            AccessGrantId = current.AccessGrantId, Permission = ArtyPermissions.Users.Manage,
            Reason = version.Reason, CorrelationId = version.IdempotencyKey.ToString("D"),
            RequestMethod = version.IsEnabled ? "PUT" : "POST",
            RequestPath = $"/api/admin/targets/{target.Kind}/{target.Id:D}/users/synchronization/sources/{source.Id:D}" +
                (version.IsEnabled ? string.Empty : "/disable"),
            OccurredAtUtc = version.CreatedAtUtc
        };
        db.SecurityAuditEvents.Add(audit);
        try
        {
            // One SaveChanges is atomic on the relational provider: current pointer,
            // immutable version, and canonical security audit commit together.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            DiscardPending();
            _ = await directory.RequireManagementAsync(target, cancellationToken);
            return await ReplayAsync(target, source.Id, version.IdempotencyKey,
                version.RequestFingerprint, current, cancellationToken)
                ?? throw Error(409, "concurrency_conflict", "The source changed. Refresh before submitting a new operation.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            DiscardPending();
            _ = await directory.RequireManagementAsync(target, cancellationToken);
            return await ReplayAsync(target, source.Id, version.IdempotencyKey,
                version.RequestFingerprint, current, cancellationToken)
                ?? throw Error(409, "source_conflict", "Another operation already created this source or version.");
        }
        finally
        {
            // These instances belong to this operation only. Do not clear caller state.
            DiscardPending();
        }
        return new(Project(target, source, version), ProjectVersion(version), false);

        void DiscardPending()
        {
            db.Entry(source).State = EntityState.Detached;
            db.Entry(version).State = EntityState.Detached;
            db.Entry(audit).State = EntityState.Detached;
        }
    }

    private async Task<ApplicationUserSyncSourceChangeResult?> ReplayAsync(
        ApplicationUserDirectoryTarget target, Guid sourceId, Guid operationId,
        string fingerprint, ActiveSecurityContext issued, CancellationToken cancellationToken)
    {
        var version = await db.ApplicationUserSyncSourceVersions.AsNoTracking().SingleOrDefaultAsync(
            value => value.TargetOrganizationId == target.Id && value.SourceId == sourceId &&
                value.IdempotencyKey == operationId, cancellationToken);
        if (version is null) return null;
        if (version.RequestFingerprint != fingerprint)
            throw Error(409, "idempotency_conflict", "The operation identity was already used for different input.");
        var source = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
        var current = await CurrentVersionAsync(source, cancellationToken);
        await VerifySameAsync(target, issued, cancellationToken);
        return new(Project(target, source, current), ProjectVersion(version), true);
    }

    private async Task<OrganizationIdentityProvider> AuthorityAsync(Guid targetId, Guid id,
        CancellationToken cancellationToken) =>
        await db.OrganizationIdentityProviders.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == id && value.OrganizationId == targetId &&
            value.ProviderType == IdentityProviderType.MicrosoftEntra &&
            value.IsEnabled && value.Organization.IsActive, cancellationToken)
        ?? throw Error(403, "authority_denied", "The identity authority is not enabled for this target.");

    private async Task<RoleSnapshot> RoleAsync(
        ApplicationUserDirectoryTarget target,
        ActiveSecurityContext current,
        Guid roleId,
        CancellationToken cancellationToken)
    {
        var role =
            await db.ArtyRoles
                .AsNoTracking()
                .Include(
                    value =>
                        value.RolePermissions)
                .ThenInclude(
                    value =>
                        value.Permission)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == roleId,
                    cancellationToken);

        if (role is null)
        {
            throw Error(
                403,
                "role_denied",
                "Choose a canonical role available to the active target.");
        }

        /*
         * Synchronization may provision the first user assigned to the
         * canonical Standard User role, so that built-in role cannot require
         * an existing target membership.
         *
         * Custom roles remain target-bound. An arbitrary organization-scoped
         * role in the global role table is not sufficient authority for a
         * target organization.
         */
        if (
            !string.Equals(
                role.Scope,
                "Organization",
                StringComparison.Ordinal))
        {
            throw Error(
                403,
                "role_denied",
                "Choose a canonical organization role.");
        }

        var isStandardUserRole =
            role.Id ==
            StandardUserRoleId;

        var isTargetBoundRole =
            false;

        if (isStandardUserRole)
        {
            isTargetBoundRole =
                true;
        }
        else
        {
            isTargetBoundRole =
                await db.OrganizationMemberships
                    .AsNoTracking()
                    .AnyAsync(
                        member =>
                            member.OrganizationId ==
                                target.Id &&
                            member.RoleId ==
                                role.Id &&
                            member.User.IsActive &&
                            member.Organization.IsActive,
                        cancellationToken);
        }

        if (!isTargetBoundRole)
        {
            throw Error(
                403,
                "role_denied",
                "Choose a canonical role available to the active target.");
        }

        var permissions =
            role.RolePermissions
                .Select(
                    value =>
                        value.Permission.Name)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        if (
            string.IsNullOrWhiteSpace(
                role.Name) ||
            role.Name.Length > 100 ||
            permissions.Any(
                value =>
                    !ArtyPermissions.IsDefined(
                        value)) ||
            permissions
                .Distinct(
                    StringComparer.Ordinal)
                .Count() !=
            permissions.Length)
        {
            throw Error(
                409,
                "role_invalid",
                "The selected role contains invalid or duplicate permission entries.");
        }

        if (
            permissions.Any(
                value =>
                    !current.HasPermission(
                        value))
        )
        {
            throw Error(
                403,
                "role_escalation_denied",
                "The initial role cannot exceed your effective target permissions.");
        }

        if (
            current.AccessPath ==
            AccessPath.ProviderDelegated)
        {
            var actorPermissions =
                await db.OrganizationMemberships
                    .AsNoTracking()
                    .Where(
                        member =>
                            member.OrganizationId ==
                                current.ActorOrganizationId &&
                            member.UserId ==
                                current.UserId.ToString() &&
                            member.User.IsActive &&
                            member.Organization.IsActive)
                    .SelectMany(
                        member =>
                            member.Role.RolePermissions
                                .Select(
                                    value =>
                                        value.Permission.Name))
                    .ToArrayAsync(
                        cancellationToken);

            var actorCeiling =
                actorPermissions.ToHashSet(
                    StringComparer.Ordinal);

            if (
                permissions.Any(
                    value =>
                        !actorCeiling.Contains(
                            value))
            )
            {
                throw Error(
                    403,
                    "actor_role_ceiling_denied",
                    "The initial role exceeds the provider membership's permissions.");
            }
        }

        return new(
            role.Name,
            Fingerprint(
                new
                {
                    role.Id,
                    role.Name,
                    role.Scope,
                    Permissions =
                        permissions
                }));
    }
    private async Task<ActiveSecurityContext> VerifySameAsync(ApplicationUserDirectoryTarget target,
        ActiveSecurityContext issued, CancellationToken cancellationToken)
    {
        var current = await directory.RequireManagementAsync(target, cancellationToken);
        if (current.UserId != issued.UserId || current.TargetOrganizationId != issued.TargetOrganizationId ||
            current.ActorOrganizationId != issued.ActorOrganizationId || current.AccessPath != issued.AccessPath ||
            current.Designation != issued.Designation || current.AccessGrantId != issued.AccessGrantId ||
            current.AssessmentId != issued.AssessmentId)
            throw Error(409, "context_changed", "The administrative context changed during this operation.");
        return current;
    }

    private async Task<ApplicationUserSyncSource> RequiredSourceAsync(Guid targetId, Guid sourceId,
        CancellationToken cancellationToken)
    {
        ValidateId(sourceId);
        return await db.ApplicationUserSyncSources.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == sourceId && value.TargetOrganizationId == targetId, cancellationToken)
            ?? throw Error(404, "not_found", "The source was not found in the active target.");
    }

    private async Task<ApplicationUserSyncSourceVersion> CurrentVersionAsync(ApplicationUserSyncSource source,
        CancellationToken cancellationToken) =>
        await db.ApplicationUserSyncSourceVersions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.SourceId == source.Id && value.TargetOrganizationId == source.TargetOrganizationId &&
            value.VersionNumber == source.CurrentVersionNumber, cancellationToken) ?? throw Corrupt();

    private static void ValidateExpected(ApplicationUserSyncSource? source, Guid? expected)
    {
        if (source is null && expected.HasValue)
            throw Error(404, "not_found", "The source no longer exists in the active target.");
        if (source is not null && (expected is null || source.ConcurrencyToken != expected.Value))
            throw Error(409, "concurrency_conflict", "Supply the current source concurrency token.");
    }

    private static void ValidateConnection(ComplianceMicrosoftResolvedConnection connection,
        ApplicationUserDirectoryTarget target, ApplicationUserSyncPreviewRequest request,
        OrganizationIdentityProvider authority)
    {
        var cloud = ComplianceMicrosoftRuntimeRules.ResolveCloud(connection.CloudEnvironment);
        if (!Guid.TryParse(authority.ExternalTenantId, out var tenantId) ||
            connection.TargetOrganizationId != target.Id ||
            connection.ConnectionId != request.ConnectionId ||
            connection.ConnectionVersionId != request.ConnectionVersionId ||
            connection.DirectoryTenantId != tenantId || tenantId == Guid.Empty ||
            connection.GraphRoot != cloud.GraphRoot || connection.AuthorityRoot != cloud.AuthorityRoot ||
            authority.Issuer != $"{cloud.AuthorityRoot.AbsoluteUri.TrimEnd('/')}/{tenantId:D}/v2.0" ||
            connection.AuthenticationMode != ComplianceMicrosoftRuntimeRules.ApplicationOAuthAuthenticationMode ||
            string.IsNullOrWhiteSpace(connection.ConnectionFingerprint) || connection.ConnectionFingerprint.Length > 256)
            throw Error(403, "connection_denied", "The connection does not match the selected target and identity authority.");
    }

    private static string ConnectionStamp(ComplianceMicrosoftResolvedConnection value) => Fingerprint(new {
        value.ConnectionId, value.ConnectionVersionId, value.TargetOrganizationId, value.VersionNumber,
        value.CloudEnvironment, value.AuthenticationMode, value.ConnectionFingerprint,
        Graph = value.GraphRoot.AbsoluteUri, Authority = value.AuthorityRoot.AbsoluteUri,
        value.DirectoryTenantId, value.ClientId, value.CredentialReference,
        Scopes = value.ApprovedScopes.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
        Hosts = value.ApprovedHosts.OrderBy(x => x, StringComparer.Ordinal).ToArray()
    });

    private static void ValidatePreview(ApplicationUserSyncPreviewResult preview,
        ApplicationUserDirectoryTarget target, ApplicationUserSyncPreviewRequest request)
    {
        if (preview.TargetId != target.Id || preview.TargetKind != target.Kind ||
            preview.IdentityProviderId != request.IdentityProviderId ||
            preview.EnterpriseApplicationId != request.EnterpriseApplicationId ||
            preview.ConnectionId != request.ConnectionId || preview.ConnectionVersionId != request.ConnectionVersionId ||
            preview.ServicePrincipalId == Guid.Empty || !preview.ApplicationEnabled ||
            string.IsNullOrWhiteSpace(preview.ApplicationName) || preview.ApplicationName.Length > 256 ||
            preview.StartedAtUtc.Kind != DateTimeKind.Utc || preview.CompletedAtUtc.Kind != DateTimeKind.Utc ||
            preview.CompletedAtUtc < preview.StartedAtUtc || preview.CompletedAtUtc > DateTime.UtcNow.AddSeconds(5) ||
            preview.CompletedAtUtc < DateTime.UtcNow.AddMinutes(-3) || preview.PagesRead < 1)
            throw Error(409, "preview_invalid", "The server preview did not verify an enabled, matching application.");
    }

    private void RequireCleanUnitOfWork()
    {
        if (db.ChangeTracker.HasChanges())
            throw Error(409, "unit_of_work_dirty", "Pending unrelated changes prevent source approval.");
    }

    private static void ValidateId(Guid sourceId)
    {
        if (sourceId == Guid.Empty) throw Error(400, "identity_invalid", "A source identity is required.");
    }

    private static string NormalizeReason(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 400 || value.Any(char.IsControl))
            throw Error(400, "reason_invalid", "Provide a reason of 1 to 400 characters without control characters.");
        return value.Trim();
    }

    private static string Fingerprint<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value))));

    private static ApplicationUserSyncSourceResult Project(ApplicationUserDirectoryTarget target,
        ApplicationUserSyncSource source, ApplicationUserSyncSourceVersion version) =>
        new(target.Kind, target.Id, source.Id, source.IdentityProviderId, source.EnterpriseApplicationId,
            source.ConcurrencyToken, source.CurrentVersionNumber, ProjectVersion(version));

    private static ApplicationUserSyncSourceVersionResult ProjectVersion(ApplicationUserSyncSourceVersion value) =>
        new(value.Id, value.VersionNumber, value.IsEnabled, value.ConnectionId, value.ConnectionVersionId,
            value.ConnectionFingerprint, value.DirectoryTenantId, value.AuthorityIssuer,
            value.ServicePrincipalId, value.ApplicationName, value.AssignmentRequired,
            value.InitialRoleId, value.InitialRoleName, value.RolePermissionsFingerprint,
            value.AssignmentPreviewCompletedAtUtc, value.ApprovedByUserId, value.ActorOrganizationId,
            value.AccessPath, value.Designation, value.AccessGrantId, value.Reason, value.CreatedAtUtc);

    private static ApplicationUserDirectoryException Corrupt() =>
        Error(409, "version_missing", "The current source version is unavailable. No configuration was substituted.");

    private static ApplicationUserDirectoryException Error(int status, string code, string message) =>
        new(status, "users.sync-source." + code, message);

    private sealed record RoleSnapshot(string Name, string Fingerprint);
}
