using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Services.Administration;

/// <summary>
/// Reconciles one previously approved Enterprise Application source into
/// canonical Arty users and memberships. Microsoft application roles remain
/// provenance only; the approved InitialRoleId is used only when this source
/// creates a new target membership.
/// </summary>
public sealed class ApplicationUserSynchronizationService(
    ArtyDbContext db,
    ApplicationUserDirectoryService directory,
    IApplicationUserSyncPreviewService previews,
    IApplicationUserSyncConnectionResolver connections,
    IConfiguration configuration)
{
    private static readonly TimeSpan StaleRunAge = TimeSpan.FromMinutes(10);

    public async Task<ApplicationUserSynchronizationRunResult> SynchronizeAsync(
        ApplicationUserDirectoryTarget target,
        Guid sourceId,
        SynchronizeApplicationUsersRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (sourceId == Guid.Empty || request.IdempotencyKey == Guid.Empty ||
            request.ExpectedSourceConcurrencyToken == Guid.Empty)
            throw Error(400, "identity_invalid", "Source, operation, and concurrency identities are required.");
        var reason = NormalizeReason(request.Reason);
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        RequireCleanUnitOfWork();

        var source = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
        if (source.ConcurrencyToken != request.ExpectedSourceConcurrencyToken)
            throw Error(409, "concurrency_conflict", "Reload the approved source before synchronizing.");
        var version = await CurrentVersionAsync(source, cancellationToken);
        if (!version.IsEnabled)
            throw Error(409, "source_disabled", "The approved synchronization source is disabled.");
        var configuredApplicationText = configuration["Entra:ClientId"];
        if (!Guid.TryParse(configuredApplicationText, out var configuredApplicationId) ||
            configuredApplicationId == Guid.Empty || configuredApplicationId != source.EnterpriseApplicationId)
            throw Error(409, "application_identity_mismatch",
                "The approved Enterprise Application is not the application configured for Arty authentication.");

        var fingerprint = Fingerprint(new
        {
            Operation = "Synchronize",
            target.Kind,
            target.Id,
            SourceId = sourceId,
            request.IdempotencyKey,
            request.ExpectedSourceConcurrencyToken,
            Reason = reason
        });

        var replay = await db.ApplicationUserSyncRuns.AsNoTracking().SingleOrDefaultAsync(
            value => value.SourceId == sourceId && value.IdempotencyKey == request.IdempotencyKey,
            cancellationToken);
        if (replay is not null)
            return Replay(target, replay, fingerprint);

        var validated = await ValidateConfigurationAsync(target, source, version, issued, cancellationToken);
        await CloseStaleRunAsync(target, sourceId, issued, cancellationToken);

        var run = new ApplicationUserSyncRun
        {
            SourceId = sourceId,
            TargetOrganizationId = target.Id,
            SourceVersionId = version.Id,
            SourceVersionNumber = version.VersionNumber,
            SourceConcurrencyToken = source.ConcurrencyToken,
            IdempotencyKey = request.IdempotencyKey,
            RequestFingerprint = fingerprint,
            Status = ApplicationUserSyncRunStatuses.Running,
            StartedAtUtc = DateTime.UtcNow,
            RequestedByUserId = issued.UserId,
            ActorOrganizationId = issued.ActorOrganizationId,
            AccessPath = issued.AccessPath.ToString(),
            Designation = issued.Designation?.ToString(),
            AccessGrantId = issued.AccessGrantId,
            Reason = reason
        };
        db.ApplicationUserSyncRuns.Add(run);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var raced = await db.ApplicationUserSyncRuns.AsNoTracking().SingleOrDefaultAsync(
                value => value.SourceId == sourceId && value.IdempotencyKey == request.IdempotencyKey,
                cancellationToken);
            if (raced is not null)
                return Replay(target, raced, fingerprint);
            throw Error(409, "run_conflict", "Another synchronization is already active for this source.");
        }

        try
        {
            var previewRequest = new ApplicationUserSyncPreviewRequest(
                source.IdentityProviderId,
                source.EnterpriseApplicationId,
                version.ConnectionId,
                version.ConnectionVersionId);
            var preview = await previews.PreviewAsync(target, previewRequest, cancellationToken);
            ValidatePreview(preview, target, source, version);

            var current = await VerifySameAsync(target, issued, cancellationToken);
            var latestSource = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
            if (latestSource.ConcurrencyToken != source.ConcurrencyToken ||
                latestSource.CurrentVersionNumber != source.CurrentVersionNumber)
                throw Error(409, "source_changed", "The approved source changed during synchronization.");
            var latestVersion = await CurrentVersionAsync(latestSource, cancellationToken);
            if (!latestVersion.IsEnabled || latestVersion.Id != version.Id)
                throw Error(409, "source_changed", "The approved source changed during synchronization.");
            var lastValidation = await ValidateConfigurationAsync(
                target, latestSource, latestVersion, current, cancellationToken);
            if (lastValidation.RoleFingerprint != validated.RoleFingerprint ||
                lastValidation.ConnectionFingerprint != validated.ConnectionFingerprint ||
                lastValidation.AuthorityStamp != validated.AuthorityStamp)
                throw Error(409, "source_dependency_changed", "Source authority, role, or connection changed during synchronization.");

            return await ApplyAsync(target, latestSource, latestVersion, run.Id, preview, current, cancellationToken);
        }
        catch (Exception exception)
        {
            await FailRunAsync(run.Id, issued, exception);
            throw;
        }
    }

    public async Task<ApplicationUserSynchronizationRunResult>
        SynchronizeScheduledAsync(
            Guid targetOrganizationId,
            Guid sourceId,
            Guid idempotencyKey,
            CancellationToken cancellationToken = default)
    {
        if (
            targetOrganizationId == Guid.Empty ||
            sourceId == Guid.Empty ||
            idempotencyKey == Guid.Empty)
        {
            throw Error(
                400,
                "scheduled_identity_invalid",
                "Target, source, and operation identities are required for scheduled synchronization.");
        }

        /*
         * Routine reconciliation is target-owned server work.
         * It does not impersonate a currently signed-in administrator and
         * does not use an external/delegated access grant. The immutable
         * approved source version remains the authority for:
         *   - Entra tenant/application identity,
         *   - exact Microsoft connection version,
         *   - initial Arty role and permission fingerprint.
         *
         * RequestedByUserId on the durable run retains the immutable
         * source-version approver only as approval provenance. Security
         * audit rows identify the execution as System and contain no
         * interactive UserId.
         */
        const string reason =
            "Routine server reconciliation of the approved Enterprise Application user source.";

        var target =
            new ApplicationUserDirectoryTarget(
                "Organization",
                targetOrganizationId);

        RequireCleanUnitOfWork();

        var source =
            await RequiredSourceAsync(
                targetOrganizationId,
                sourceId,
                cancellationToken);

        var version =
            await CurrentVersionAsync(
                source,
                cancellationToken);

        if (!version.IsEnabled)
        {
            throw Error(
                409,
                "source_disabled",
                "The approved synchronization source is disabled.");
        }

        var configuredApplicationText =
            configuration["Entra:ClientId"];

        if (
            !Guid.TryParse(
                configuredApplicationText,
                out var configuredApplicationId) ||
            configuredApplicationId == Guid.Empty ||
            configuredApplicationId !=
                source.EnterpriseApplicationId)
        {
            throw Error(
                409,
                "application_identity_mismatch",
                "The approved Enterprise Application is not the application configured for Arty authentication.");
        }

        var systemContext =
            await CreateScheduledSecurityContextAsync(
                target,
                version,
                cancellationToken);

        var fingerprint =
            Fingerprint(
                new
                {
                    Operation =
                        "ScheduledSynchronize",

                    TargetOrganizationId =
                        targetOrganizationId,

                    SourceId =
                        sourceId,

                    SourceVersionId =
                        version.Id,

                    SourceConcurrencyToken =
                        source.ConcurrencyToken,

                    IdempotencyKey =
                        idempotencyKey
                });

        var replay =
            await db.ApplicationUserSyncRuns
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.SourceId ==
                            sourceId &&
                        value.IdempotencyKey ==
                            idempotencyKey,
                    cancellationToken);

        if (replay is not null)
        {
            return Replay(
                target,
                replay,
                fingerprint);
        }

        var validated =
            await ValidateScheduledConfigurationAsync(
                target,
                source,
                version,
                systemContext,
                cancellationToken);

        await CloseStaleRunAsync(
            target,
            sourceId,
            systemContext,
            cancellationToken,
            systemExecution:
                true);

        var run =
            new ApplicationUserSyncRun
            {
                SourceId =
                    sourceId,

                TargetOrganizationId =
                    targetOrganizationId,

                SourceVersionId =
                    version.Id,

                SourceVersionNumber =
                    version.VersionNumber,

                SourceConcurrencyToken =
                    source.ConcurrencyToken,

                IdempotencyKey =
                    idempotencyKey,

                RequestFingerprint =
                    fingerprint,

                Status =
                    ApplicationUserSyncRunStatuses
                        .Running,

                StartedAtUtc =
                    DateTime.UtcNow,

                /*
                 * Approval provenance only. This is not an assertion that
                 * the approver initiated the server-owned run.
                 */
                RequestedByUserId =
                    version.ApprovedByUserId,

                ActorOrganizationId =
                    null,

                AccessPath =
                    "System",

                Designation =
                    "ScheduledEnterpriseApplicationSync",

                AccessGrantId =
                    null,

                Reason =
                    reason
            };

        db.ApplicationUserSyncRuns.Add(
            run);

        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();

            var raced =
                await db.ApplicationUserSyncRuns
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.SourceId ==
                                sourceId &&
                            value.IdempotencyKey ==
                                idempotencyKey,
                        cancellationToken);

            if (raced is not null)
            {
                return Replay(
                    target,
                    raced,
                    fingerprint);
            }

            throw;
        }

        try
        {
            var previewRequest =
                new ApplicationUserSyncPreviewRequest(
                    source.IdentityProviderId,
                    source.EnterpriseApplicationId,
                    version.ConnectionId,
                    version.ConnectionVersionId);

            var preview =
                await previews.PreviewScheduledAsync(
                    target,
                    previewRequest,
                    cancellationToken);

            ValidatePreview(
                preview,
                target,
                source,
                version);

            db.ChangeTracker.Clear();

            var latestSource =
                await RequiredSourceAsync(
                    targetOrganizationId,
                    sourceId,
                    cancellationToken);

            if (
                latestSource.ConcurrencyToken !=
                    source.ConcurrencyToken ||
                latestSource.CurrentVersionNumber !=
                    version.VersionNumber)
            {
                throw Error(
                    409,
                    "source_changed",
                    "The approved source changed during scheduled synchronization.");
            }

            var latestVersion =
                await CurrentVersionAsync(
                    latestSource,
                    cancellationToken);

            if (
                !latestVersion.IsEnabled ||
                latestVersion.Id !=
                    version.Id)
            {
                throw Error(
                    409,
                    "source_changed",
                    "The approved source changed during scheduled synchronization.");
            }

            var latestSystemContext =
                await CreateScheduledSecurityContextAsync(
                    target,
                    latestVersion,
                    cancellationToken);

            var lastValidation =
                await ValidateScheduledConfigurationAsync(
                    target,
                    latestSource,
                    latestVersion,
                    latestSystemContext,
                    cancellationToken);

            if (
                lastValidation.RoleFingerprint !=
                    validated.RoleFingerprint ||
                lastValidation.ConnectionFingerprint !=
                    validated.ConnectionFingerprint ||
                lastValidation.AuthorityStamp !=
                    validated.AuthorityStamp)
            {
                throw Error(
                    409,
                    "source_dependency_changed",
                    "Source authority, role, or connection changed during scheduled synchronization.");
            }

            return await ApplyAsync(
                target,
                latestSource,
                latestVersion,
                run.Id,
                preview,
                latestSystemContext,
                cancellationToken,
                systemExecution:
                    true);
        }
        catch (Exception exception)
        {
            await FailRunAsync(
                run.Id,
                systemContext,
                exception,
                systemExecution:
                    true);

            throw;
        }
    }
    public async Task<ApplicationUserSynchronizationHealthResult> HealthAsync(
        ApplicationUserDirectoryTarget target, Guid sourceId,
        CancellationToken cancellationToken = default)
    {
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        var source = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
        var version = await CurrentVersionAsync(source, cancellationToken);
        var latest = await db.ApplicationUserSyncRuns.AsNoTracking()
            .Where(value => value.SourceId == sourceId && value.TargetOrganizationId == target.Id)
            .OrderByDescending(value => value.StartedAtUtc).ThenByDescending(value => value.Id)
            .FirstOrDefaultAsync(cancellationToken);
        var lastSuccess = await db.ApplicationUserSyncRuns.AsNoTracking()
            .Where(value => value.SourceId == sourceId &&
                value.Status == ApplicationUserSyncRunStatuses.Succeeded && value.CompletedAtUtc != null)
            .MaxAsync(value => (DateTime?)value.CompletedAtUtc, cancellationToken);
        var currentCount = await db.ApplicationUserSyncManagedPrincipals.AsNoTracking()
            .CountAsync(value => value.SourceId == sourceId && value.IsCurrent, cancellationToken);
        await VerifySameAsync(target, issued, cancellationToken);
        return new(target.Kind, target.Id, sourceId,
            version.IsEnabled ? "Approved" : "Disabled", source.CurrentVersionNumber,
            source.ConcurrencyToken, latest?.Status ?? "NeverRun", latest?.StartedAtUtc,
            latest?.CompletedAtUtc, lastSuccess, currentCount, latest?.FailureStatusCode,
            latest?.FailureCode, latest?.FailureMessage);
    }

    public async Task<ApplicationUserSynchronizationRunsResult> RunsAsync(
        ApplicationUserDirectoryTarget target, Guid sourceId, int take = 25,
        CancellationToken cancellationToken = default)
    {
        var issued = await directory.RequireManagementAsync(target, cancellationToken);
        if (take is < 1 or > 100)
            throw Error(400, "query_invalid", "Run history page size must be between 1 and 100.");
        _ = await RequiredSourceAsync(target.Id, sourceId, cancellationToken);
        var runs = await db.ApplicationUserSyncRuns.AsNoTracking()
            .Where(value => value.SourceId == sourceId && value.TargetOrganizationId == target.Id)
            .OrderByDescending(value => value.StartedAtUtc).ThenByDescending(value => value.Id)
            .Take(take).ToArrayAsync(cancellationToken);
        await VerifySameAsync(target, issued, cancellationToken);
        return new(target.Kind, target.Id, sourceId,
            runs.Select(value => Project(target, value, false)).ToArray());
    }

    private async Task<ApplicationUserSynchronizationRunResult> ApplyAsync(
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncSource source,
        ApplicationUserSyncSourceVersion version,
        Guid runId,
        ApplicationUserSyncPreviewResult preview,
        ActiveSecurityContext current,
        CancellationToken cancellationToken,
        bool systemExecution = false)
    {
        IDbContextTransaction? transaction = null;
        if (db.Database.IsRelational())
            transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            db.ChangeTracker.Clear();
            var run = await db.ApplicationUserSyncRuns.SingleAsync(value => value.Id == runId, cancellationToken);
            if (run.Status != ApplicationUserSyncRunStatuses.Running)
                throw Error(409, "run_not_active", "The synchronization run is no longer active.");
            var liveSource = await db.ApplicationUserSyncSources.AsNoTracking().SingleAsync(
                value => value.Id == source.Id && value.TargetOrganizationId == target.Id, cancellationToken);
            if (liveSource.ConcurrencyToken != source.ConcurrencyToken ||
                liveSource.CurrentVersionNumber != version.VersionNumber)
                throw Error(409, "source_changed", "The approved source changed before reconciliation.");

            var now = DateTime.UtcNow;
            var usersByObject = preview.Users.OrderBy(value => value.DirectoryObjectId).ToArray();
            if (usersByObject.Select(value => value.DirectoryObjectId).Distinct().Count() != usersByObject.Length)
                throw Error(409, "preview_duplicate", "The assignment snapshot contains duplicate directory users.");
            var profiles = usersByObject.ToDictionary(value => value.DirectoryObjectId, NormalizeProfile);
            var objectStrings = usersByObject.Select(value => value.DirectoryObjectId.ToString("D")).ToArray();
            var tenant = version.DirectoryTenantId.ToString("D");

            var identities = await db.UserExternalIdentities.Include(value => value.User)
                .Where(value => value.ProviderType == IdentityProviderType.MicrosoftEntra &&
                    value.ExternalTenantId == tenant && value.ExternalObjectId != null &&
                    objectStrings.Contains(value.ExternalObjectId))
                .ToArrayAsync(cancellationToken);
            if (identities.Any(value => value.Issuer != version.AuthorityIssuer))
                throw Error(409, "identity_authority_conflict", "An existing directory identity is bound to another issuer.");
            var identityByObject = identities.ToDictionary(
                value => Guid.Parse(value.ExternalObjectId!), value => value);

            var links = await db.ApplicationUserSyncManagedPrincipals
                .Where(value => value.SourceId == source.Id && value.TargetOrganizationId == target.Id)
                .ToArrayAsync(cancellationToken);
            var linkByObject = links.ToDictionary(value => value.DirectoryObjectId);
            var linkByUser = links.ToDictionary(value => value.UserId, StringComparer.Ordinal);

            var relatedUserIds = identities.Select(value => value.UserId)
                .Concat(links.Select(value => value.UserId)).Distinct(StringComparer.Ordinal).ToArray();
            var memberships = relatedUserIds.Length == 0
                ? Array.Empty<OrganizationMembership>()
                : await db.OrganizationMemberships.Where(value =>
                    value.OrganizationId == target.Id && relatedUserIds.Contains(value.UserId))
                    .ToArrayAsync(cancellationToken);
            var membershipByUser = memberships.ToDictionary(value => value.UserId, StringComparer.Ordinal);

            var enabledSourceIds = await db.ApplicationUserSyncSources.AsNoTracking()
                .Where(root => root.TargetOrganizationId == target.Id &&
                    db.ApplicationUserSyncSourceVersions.Any(versionRow =>
                        versionRow.SourceId == root.Id &&
                        versionRow.TargetOrganizationId == root.TargetOrganizationId &&
                        versionRow.VersionNumber == root.CurrentVersionNumber && versionRow.IsEnabled))
                .Select(value => value.Id).ToArrayAsync(cancellationToken);
            var otherCurrent = await db.ApplicationUserSyncManagedPrincipals
                .Where(value => value.TargetOrganizationId == target.Id && value.SourceId != source.Id &&
                    value.IsCurrent && enabledSourceIds.Contains(value.SourceId))
                .OrderBy(value => value.SourceId).ThenBy(value => value.Id)
                .ToArrayAsync(cancellationToken);

            var createdUsers = 0;
            var updatedUsers = 0;
            var createdIdentities = 0;
            var createdMemberships = 0;
            var removedMemberships = 0;
            var preservedMemberships = 0;
            var inactiveUsers = 0;
            var disabledUsers = 0;
            var observedObjects = usersByObject.Select(value => value.DirectoryObjectId).ToHashSet();

            foreach (var item in usersByObject)
            {
                var profile = profiles[item.DirectoryObjectId];
                identityByObject.TryGetValue(item.DirectoryObjectId, out var identity);
                var canonical = identity?.User;

                if (!item.DirectoryAccountEnabled)
                {
                    disabledUsers++;
                    if (canonical is not null)
                    {
                        var link = EnsureLink(source, run, item, canonical, linkByObject, linkByUser, now);
                        link.DirectoryAccountEnabled = false;
                        link.IsCurrent = false;
                        link.RemovedAtUtc ??= now;
                        ReconcileRemoval(link, membershipByUser, otherCurrent,
                            ref removedMemberships, ref preservedMemberships);
                    }
                    continue;
                }

                if (canonical is null)
                {
                    canonical = new User
                    {
                        Id = Guid.NewGuid().ToString("D"),
                        DisplayName = profile.DisplayName,
                        Email = profile.Email,
                        IsActive = true,
                        CreatedAtUtc = now
                    };
                    identity = new UserExternalIdentity
                    {
                        User = canonical,
                        UserId = canonical.Id,
                        ProviderType = IdentityProviderType.MicrosoftEntra,
                        Issuer = version.AuthorityIssuer,
                        Subject = ProvisionedEntraIdentitySubject.Create(
                            version.DirectoryTenantId, item.DirectoryObjectId),
                        ExternalTenantId = tenant,
                        ExternalObjectId = item.DirectoryObjectId.ToString("D"),
                        CreatedAtUtc = now
                    };
                    db.AddRange(canonical, identity);
                    identityByObject[item.DirectoryObjectId] = identity;
                    createdUsers++;
                    createdIdentities++;
                }
                else if (canonical.IsActive)
                {
                    var changed = false;
                    if (!string.Equals(canonical.DisplayName, profile.DisplayName, StringComparison.Ordinal))
                    {
                        canonical.DisplayName = profile.DisplayName;
                        changed = true;
                    }
                    if (!string.Equals(canonical.Email, profile.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        canonical.Email = profile.Email;
                        changed = true;
                    }
                    if (changed) updatedUsers++;
                }

                var currentLink = EnsureLink(source, run, item, canonical, linkByObject, linkByUser, now);
                currentLink.DirectoryAccountEnabled = true;
                currentLink.LastSeenRunId = run.Id;
                currentLink.LastSeenAtUtc = now;

                if (!canonical.IsActive)
                {
                    inactiveUsers++;
                    currentLink.IsCurrent = false;
                    currentLink.RemovedAtUtc ??= now;
                    ReconcileRemoval(currentLink, membershipByUser, otherCurrent,
                        ref removedMemberships, ref preservedMemberships);
                    continue;
                }

                currentLink.IsCurrent = true;
                currentLink.RemovedAtUtc = null;
                if (membershipByUser.TryGetValue(canonical.Id, out var membership))
                {
                    if (currentLink.OwnsMembership &&
                        (currentLink.MembershipId != membership.Id ||
                         currentLink.ManagedRoleId != membership.RoleId))
                    {
                        currentLink.OwnsMembership = false;
                        currentLink.ManagedRoleId = null;
                    }
                    currentLink.MembershipId = membership.Id;
                    preservedMemberships++;
                }
                else
                {
                    membership = new OrganizationMembership
                    {
                        User = canonical,
                        UserId = canonical.Id,
                        OrganizationId = target.Id,
                        RoleId = version.InitialRoleId,
                        CreatedAtUtc = now
                    };
                    db.OrganizationMemberships.Add(membership);
                    membershipByUser[canonical.Id] = membership;
                    currentLink.MembershipId = membership.Id;
                    currentLink.OwnsMembership = true;
                    currentLink.ManagedRoleId = version.InitialRoleId;
                    createdMemberships++;
                }
            }

            foreach (var link in links.Where(value => !observedObjects.Contains(value.DirectoryObjectId)))
            {
                link.DirectoryAccountEnabled = false;
                link.IsCurrent = false;
                link.LastSeenRunId = run.Id;
                link.LastSeenAtUtc = now;
                link.RemovedAtUtc ??= now;
                ReconcileRemoval(link, membershipByUser, otherCurrent,
                    ref removedMemberships, ref preservedMemberships);
            }

            run.Status = ApplicationUserSyncRunStatuses.Succeeded;
            run.CompletedAtUtc = now;
            run.ObservedUserCount = usersByObject.Length;
            run.EligibleDirectoryUserCount = usersByObject.Count(value => value.DirectoryAccountEnabled);
            run.CreatedUserCount = createdUsers;
            run.UpdatedUserCount = updatedUsers;
            run.CreatedIdentityCount = createdIdentities;
            run.CreatedMembershipCount = createdMemberships;
            run.RemovedMembershipCount = removedMemberships;
            run.PreservedMembershipCount = preservedMemberships;
            run.CanonicalInactiveUserCount = inactiveUsers;
            run.DisabledDirectoryUserCount = disabledUsers;
            run.CurrentPrincipalCount = linkByObject.Values.Count(value => value.IsCurrent);
            run.PagesRead = preview.PagesRead;
            run.IgnoredServicePrincipalAssignments = preview.IgnoredServicePrincipalAssignments;
            run.IgnoredNonUserGroupMembers = preview.IgnoredNonUserGroupMembers;

            db.SecurityAuditEvents.Add(Audit(current, target.Id, run,
                SecurityAuditOutcomes.Succeeded,
                $"SourceId={source.Id:D};RunId={run.Id:D};CreatedUsers={createdUsers};CreatedMemberships={createdMemberships};RemovedMemberships={removedMemberships}.",
                systemExecution));
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Project(target, run, false);
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            if (transaction is not null) await transaction.DisposeAsync();
        }
    }

    private ApplicationUserSyncManagedPrincipal EnsureLink(
        ApplicationUserSyncSource source,
        ApplicationUserSyncRun run,
        ApplicationUserSyncPreviewItem item,
        User user,
        IDictionary<Guid, ApplicationUserSyncManagedPrincipal> byObject,
        IDictionary<string, ApplicationUserSyncManagedPrincipal> byUser,
        DateTime now)
    {
        byObject.TryGetValue(item.DirectoryObjectId, out var byDirectoryObject);
        byUser.TryGetValue(user.Id, out var byCanonicalUser);
        if (byDirectoryObject is not null && byDirectoryObject.UserId != user.Id)
            throw Error(409, "managed_identity_conflict", "A managed directory identity points to another canonical user.");
        if (byCanonicalUser is not null && byCanonicalUser.DirectoryObjectId != item.DirectoryObjectId)
            throw Error(409, "managed_user_conflict", "A canonical user is already managed by another directory object in this source.");
        var link = byDirectoryObject ?? byCanonicalUser;
        if (link is not null)
        {
            link.LastSeenRunId = run.Id;
            link.LastSeenAtUtc = now;
            return link;
        }
        link = new ApplicationUserSyncManagedPrincipal
        {
            SourceId = source.Id,
            TargetOrganizationId = source.TargetOrganizationId,
            DirectoryObjectId = item.DirectoryObjectId,
            UserId = user.Id,
            FirstSeenRunId = run.Id,
            LastSeenRunId = run.Id,
            FirstSeenAtUtc = now,
            LastSeenAtUtc = now
        };
        db.ApplicationUserSyncManagedPrincipals.Add(link);
        byObject[item.DirectoryObjectId] = link;
        byUser[user.Id] = link;
        return link;
    }

    private void ReconcileRemoval(
        ApplicationUserSyncManagedPrincipal link,
        IDictionary<string, OrganizationMembership> membershipByUser,
        IReadOnlyList<ApplicationUserSyncManagedPrincipal> otherCurrent,
        ref int removedMemberships,
        ref int preservedMemberships)
    {
        if (!link.OwnsMembership)
            return;
        if (!membershipByUser.TryGetValue(link.UserId, out var membership) ||
            link.MembershipId != membership.Id)
        {
            link.OwnsMembership = false;
            link.ManagedRoleId = null;
            link.MembershipId = membership?.Id;
            return;
        }
        if (!link.ManagedRoleId.HasValue || membership.RoleId != link.ManagedRoleId.Value)
        {
            link.OwnsMembership = false;
            link.ManagedRoleId = null;
            preservedMemberships++;
            return;
        }
        var successor = otherCurrent.FirstOrDefault(value => value.UserId == link.UserId);
        link.OwnsMembership = false;
        link.ManagedRoleId = null;
        if (successor is not null)
        {
            successor.OwnsMembership = true;
            successor.MembershipId = membership.Id;
            successor.ManagedRoleId = membership.RoleId;
            preservedMemberships++;
            return;
        }
        link.MembershipId = null;
        db.OrganizationMemberships.Remove(membership);
        membershipByUser.Remove(link.UserId);
        removedMemberships++;
    }

    private async Task<ActiveSecurityContext>
        CreateScheduledSecurityContextAsync(
            ApplicationUserDirectoryTarget target,
            ApplicationUserSyncSourceVersion version,
            CancellationToken cancellationToken)
    {
        var permissions =
            await db.ArtyRoles
                .AsNoTracking()
                .Where(
                    role =>
                        role.Id ==
                            version.InitialRoleId)
                .SelectMany(
                    role =>
                        role.RolePermissions
                            .Select(
                                value =>
                                    value.Permission.Name))
                .ToArrayAsync(
                    cancellationToken);

        return new ActiveSecurityContext(
            version.ApprovedByUserId,
            target.Id,
            target.Id,
            null,
            AccessPath.DirectMember,
            null,
            null,
            permissions
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .ToHashSet(
                    StringComparer.Ordinal));
    }
    private Task<ValidatedConfiguration>
        ValidateScheduledConfigurationAsync(
            ApplicationUserDirectoryTarget target,
            ApplicationUserSyncSource source,
            ApplicationUserSyncSourceVersion version,
            ActiveSecurityContext current,
            CancellationToken cancellationToken) =>
        ValidateConfigurationAsync(
            target,
            source,
            version,
            current,
            cancellationToken,
            systemExecution: true);
    private async Task<ValidatedConfiguration> ValidateConfigurationAsync(
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncSource source,
        ApplicationUserSyncSourceVersion version,
        ActiveSecurityContext current,
        CancellationToken cancellationToken,
        bool systemExecution = false)
    {
        var authority = await db.OrganizationIdentityProviders.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == source.IdentityProviderId && value.OrganizationId == target.Id &&
            value.ProviderType == IdentityProviderType.MicrosoftEntra && value.IsEnabled && value.Organization.IsActive,
            cancellationToken) ?? throw Error(403, "authority_denied", "The approved Entra authority is unavailable.");
        if (!Guid.TryParse(authority.ExternalTenantId, out var tenantId) || tenantId == Guid.Empty ||
            tenantId != version.DirectoryTenantId || authority.Issuer != version.AuthorityIssuer)
            throw Error(409, "authority_changed", "The approved Entra authority no longer matches its source version.");

        var role = await db.ArtyRoles.AsNoTracking().Include(value => value.RolePermissions)
            .ThenInclude(value => value.Permission).SingleOrDefaultAsync(value => value.Id == version.InitialRoleId,
                cancellationToken) ?? throw Error(409, "role_missing", "The approved initial Arty role is unavailable.");
        var permissions = role.RolePermissions.Select(value => value.Permission.Name)
            .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        if (permissions.Any(value => !ArtyPermissions.IsDefined(value)) ||
            permissions.Any(value => !current.HasPermission(value)))
            throw Error(403, "role_escalation_denied", "The approved initial role exceeds current administrative authority.");
        if (current.AccessPath == AccessPath.ProviderDelegated)
        {
            var actorPermissions = await db.OrganizationMemberships.AsNoTracking()
                .Where(member => member.OrganizationId == current.ActorOrganizationId &&
                    member.UserId == current.UserId.ToString() && member.User.IsActive && member.Organization.IsActive)
                .SelectMany(member => member.Role.RolePermissions.Select(value => value.Permission.Name))
                .ToArrayAsync(cancellationToken);
            var ceiling = actorPermissions.ToHashSet(StringComparer.Ordinal);
            if (permissions.Any(value => !ceiling.Contains(value)))
                throw Error(403, "actor_role_ceiling_denied", "The approved initial role exceeds the provider membership's permissions.");
        }
        var roleFingerprint = Fingerprint(new { role.Id, role.Name, role.Scope, Permissions = permissions });
        if (roleFingerprint != version.RolePermissionsFingerprint || role.Name != version.InitialRoleName)
            throw Error(409, "role_changed", "The approved initial Arty role changed after source approval.");

        var connection = systemExecution
            ? await connections.ResolveForScheduledSynchronizationAsync(
                target.Id,
                version.ConnectionId,
                version.ConnectionVersionId,
                cancellationToken)
            : await connections.ResolveAsync(
                target.Id,
                version.ConnectionId,
                version.ConnectionVersionId,
                cancellationToken);
        var cloud = ComplianceMicrosoftRuntimeRules.ResolveCloud(connection.CloudEnvironment);
        if (connection.TargetOrganizationId != target.Id || connection.DirectoryTenantId != tenantId ||
            connection.ConnectionId != version.ConnectionId || connection.ConnectionVersionId != version.ConnectionVersionId ||
            connection.ConnectionFingerprint != version.ConnectionFingerprint ||
            connection.GraphRoot != cloud.GraphRoot || connection.AuthorityRoot != cloud.AuthorityRoot ||
            connection.AuthenticationMode != ComplianceMicrosoftRuntimeRules.ApplicationOAuthAuthenticationMode)
            throw Error(409, "connection_changed", "The approved immutable Microsoft connection no longer matches the source version.");
        return new(roleFingerprint, Fingerprint(new { connection.ConnectionId, connection.ConnectionVersionId,
            connection.ConnectionFingerprint, connection.DirectoryTenantId }),
            Fingerprint(new { authority.Id, authority.Issuer, authority.ExternalTenantId, authority.IsEnabled }));
    }

    private static void ValidatePreview(
        ApplicationUserSyncPreviewResult preview,
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncSource source,
        ApplicationUserSyncSourceVersion version)
    {
        if (preview.TargetKind != target.Kind || preview.TargetId != target.Id ||
            preview.IdentityProviderId != source.IdentityProviderId ||
            preview.EnterpriseApplicationId != source.EnterpriseApplicationId ||
            preview.ConnectionId != version.ConnectionId || preview.ConnectionVersionId != version.ConnectionVersionId ||
            preview.ServicePrincipalId != version.ServicePrincipalId ||
            preview.ApplicationName != version.ApplicationName ||
            preview.AssignmentRequired != version.AssignmentRequired || !preview.ApplicationEnabled ||
            preview.CompletedAtUtc < preview.StartedAtUtc || preview.CompletedAtUtc > DateTime.UtcNow.AddSeconds(5) ||
            preview.CompletedAtUtc < DateTime.UtcNow.AddMinutes(-3) || preview.PagesRead < 1)
            throw Error(409, "preview_changed", "The live Enterprise Application snapshot no longer matches the approved source.");
    }

    private async Task CloseStaleRunAsync(
        ApplicationUserDirectoryTarget target,
        Guid sourceId,
        ActiveSecurityContext current,
        CancellationToken cancellationToken,
        bool systemExecution = false)
    {
        var active = await db.ApplicationUserSyncRuns.SingleOrDefaultAsync(value =>
            value.SourceId == sourceId && value.Status == ApplicationUserSyncRunStatuses.Running,
            cancellationToken);
        if (active is null) return;
        if (active.StartedAtUtc > DateTime.UtcNow - StaleRunAge)
            throw Error(409, "run_in_progress", "A synchronization is already running for this source.");
        active.Status = ApplicationUserSyncRunStatuses.Failed;
        active.CompletedAtUtc = DateTime.UtcNow;
        active.FailureStatusCode = 409;
        active.FailureCode = "users.sync.stale_run";
        active.FailureMessage = "A previous synchronization did not complete and was closed as stale.";
        db.SecurityAuditEvents.Add(Audit(current, target.Id, active, SecurityAuditOutcomes.Failed,
            $"SourceId={sourceId:D};RunId={active.Id:D};Code={active.FailureCode}.",
            systemExecution));
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task FailRunAsync(
        Guid runId,
        ActiveSecurityContext issued,
        Exception exception,
        bool systemExecution = false)
    {
        try
        {
            db.ChangeTracker.Clear();
            var run = await db.ApplicationUserSyncRuns.SingleOrDefaultAsync(value => value.Id == runId);
            if (run is null || run.Status != ApplicationUserSyncRunStatuses.Running) return;
            var failure = SafeFailure(exception);
            run.Status = ApplicationUserSyncRunStatuses.Failed;
            run.CompletedAtUtc = DateTime.UtcNow;
            run.FailureStatusCode = failure.Status;
            run.FailureCode = failure.Code;
            run.FailureMessage = failure.Message;
            db.SecurityAuditEvents.Add(Audit(issued, run.TargetOrganizationId, run,
                SecurityAuditOutcomes.Failed,
                $"SourceId={run.SourceId:D};RunId={run.Id:D};Code={failure.Code}.",
                systemExecution));
            await db.SaveChangesAsync();
        }
        catch
        {
            // Preserve the original synchronization failure; health persistence is best effort here.
            db.ChangeTracker.Clear();
        }
    }

    private static Failure SafeFailure(Exception exception) => exception switch
    {
        ApplicationUserDirectoryException value => new(value.StatusCode, value.Code,
            value.StatusCode >= 500 ? "Synchronization failed while reconciling canonical application users." : value.Message),
        ComplianceMicrosoftRuntimeException value => new(value.StatusCode, value.Code,
            "Synchronization failed while reading or validating the approved Microsoft source."),
        OperationCanceledException => new(408, "users.sync.cancelled", "Synchronization was cancelled before completion."),
        DbUpdateConcurrencyException => new(409, "users.sync.concurrency_conflict", "Synchronization lost a concurrent persistence race."),
        DbUpdateException => new(409, "users.sync.persistence_conflict", "Synchronization could not persist an unambiguous reconciliation."),
        _ => new(500, "users.sync.failed", "Synchronization failed before reconciliation completed.")
    };

    private static (string DisplayName, string? Email) NormalizeProfile(ApplicationUserSyncPreviewItem item)
    {
        var displayName = item.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length is < 1 or > 200 || displayName.Any(char.IsControl))
            throw Error(409, "profile_invalid", "A Microsoft user has an invalid display name.");
        foreach (var candidate in new[] { item.Email, item.UserPrincipalName })
        {
            if (candidate is not null &&
                (candidate.Length > 256 || candidate.Any(char.IsControl)))
                throw Error(409, "profile_invalid", "A Microsoft user has an invalid email or user principal name.");
        }
        var email = !string.IsNullOrWhiteSpace(item.Email) ? item.Email.Trim() :
            !string.IsNullOrWhiteSpace(item.UserPrincipalName) ? item.UserPrincipalName.Trim() : null;
        return (displayName, email);
    }

    private async Task<ApplicationUserSyncSource> RequiredSourceAsync(
        Guid targetId, Guid sourceId, CancellationToken cancellationToken) =>
        await db.ApplicationUserSyncSources.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == sourceId && value.TargetOrganizationId == targetId, cancellationToken)
        ?? throw Error(404, "source_not_found", "The approved synchronization source was not found in this target.");

    private async Task<ApplicationUserSyncSourceVersion> CurrentVersionAsync(
        ApplicationUserSyncSource source, CancellationToken cancellationToken) =>
        await db.ApplicationUserSyncSourceVersions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.SourceId == source.Id && value.TargetOrganizationId == source.TargetOrganizationId &&
            value.VersionNumber == source.CurrentVersionNumber, cancellationToken)
        ?? throw Error(409, "version_missing", "The current approved source version is unavailable.");

    private async Task<ActiveSecurityContext> VerifySameAsync(
        ApplicationUserDirectoryTarget target,
        ActiveSecurityContext issued,
        CancellationToken cancellationToken)
    {
        var current = await directory.RequireManagementAsync(target, cancellationToken);
        if (current.UserId != issued.UserId || current.TargetOrganizationId != issued.TargetOrganizationId ||
            current.ActorOrganizationId != issued.ActorOrganizationId || current.AccessPath != issued.AccessPath ||
            current.Designation != issued.Designation || current.AccessGrantId != issued.AccessGrantId ||
            current.AssessmentId != issued.AssessmentId)
            throw Error(409, "context_changed", "The administrative context changed during synchronization.");
        return current;
    }

    private static ApplicationUserSynchronizationRunResult Replay(
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncRun run,
        string fingerprint)
    {
        if (!string.Equals(run.RequestFingerprint, fingerprint, StringComparison.Ordinal))
            throw Error(409, "idempotency_conflict", "The operation identity was already used for another synchronization request.");
        if (run.Status == ApplicationUserSyncRunStatuses.Succeeded)
            return Project(target, run, true);
        if (run.Status == ApplicationUserSyncRunStatuses.Failed)
            throw new ApplicationUserDirectoryException(run.FailureStatusCode ?? 409,
                run.FailureCode ?? "users.sync.previous_failure",
                run.FailureMessage ?? "The previous synchronization attempt failed.");
        throw Error(409, "run_in_progress", "The synchronization operation is already in progress.");
    }

    private void RequireCleanUnitOfWork()
    {
        if (db.ChangeTracker.HasChanges())
            throw Error(409, "unit_of_work_dirty", "Pending unrelated changes prevent synchronization.");
    }

    private static string NormalizeReason(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 400 || value.Any(char.IsControl))
            throw Error(400, "reason_invalid", "Provide a reason of 1 to 400 characters without control characters.");
        return value.Trim();
    }

    private static string Fingerprint<T>(T value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value))));

    private static SecurityAuditEvent Audit(
        ActiveSecurityContext current,
        Guid targetId,
        ApplicationUserSyncRun run,
        string outcome,
        string reason,
        bool systemExecution = false) => new()
    {
        EventType = outcome == SecurityAuditOutcomes.Succeeded
            ? "users.synchronization.succeeded" : "users.synchronization.failed",
        Outcome = outcome,
        UserId = systemExecution
            ? null
            : current.UserId.ToString("D"),
        TargetOrganizationId = targetId,
        ActorOrganizationId = systemExecution
            ? null
            : current.ActorOrganizationId,
        AccessPath = systemExecution
            ? "System"
            : current.AccessPath.ToString(),
        Designation = systemExecution
            ? "ScheduledEnterpriseApplicationSync"
            : current.Designation?.ToString(),
        AccessGrantId = systemExecution
            ? null
            : current.AccessGrantId,
        Permission = ArtyPermissions.Users.Manage,
        Reason = reason,
        CorrelationId = run.IdempotencyKey.ToString("D"),
        OccurredAtUtc = DateTime.UtcNow
    };

    private static ApplicationUserSynchronizationRunResult Project(
        ApplicationUserDirectoryTarget target,
        ApplicationUserSyncRun value,
        bool replay) => new(
        target.Kind, target.Id, value.SourceId, value.Id, value.SourceVersionId,
        value.SourceVersionNumber, value.Status, value.StartedAtUtc, value.CompletedAtUtc,
        value.ObservedUserCount, value.EligibleDirectoryUserCount, value.CreatedUserCount,
        value.UpdatedUserCount, value.CreatedIdentityCount, value.CreatedMembershipCount,
        value.RemovedMembershipCount, value.PreservedMembershipCount,
        value.CanonicalInactiveUserCount, value.DisabledDirectoryUserCount,
        value.CurrentPrincipalCount, value.PagesRead, value.IgnoredServicePrincipalAssignments,
        value.IgnoredNonUserGroupMembers, value.FailureStatusCode, value.FailureCode,
        value.FailureMessage, replay);

    private static ApplicationUserDirectoryException Error(int status, string code, string message) =>
        new(status, "users.sync." + code, message);

    private sealed record ValidatedConfiguration(
        string RoleFingerprint,
        string ConnectionFingerprint,
        string AuthorityStamp);

    private sealed record Failure(int Status, string Code, string Message);
}
