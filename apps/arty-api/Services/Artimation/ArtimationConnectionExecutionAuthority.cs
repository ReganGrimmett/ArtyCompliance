using System.Data;
using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Services.Artimation;

/// <summary>
/// Consumes existing approved Step240 sources. No caller credential authority or new credential store.
/// Safe singleton: all DbContexts and canonical tenant resolvers come from fresh per-operation scopes.
/// </summary>
public sealed partial class ArtimationConnectionExecutionAuthority(
    IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants)
    : IArtimationConnectionExecutionAuthority, IArtimationConnectionSourceAdmissionAuthority, IArtimationMicrosoftDirectoryAuthority
{
    public async Task<ArtimationConnectionRuntimeState> RequireAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var state = await ArtimationConnectionRuntimeStateReader.LoadAsync(db, targetOrganizationId,
                connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
            if(state.MicrosoftDirectory is not null)
            {
                await RequireDirectoryAsync(state,cancellationToken);
                var current=await ArtimationConnectionRuntimeStateReader.LoadAsync(db,targetOrganizationId,connectionId,connectionVersionId,expectedFingerprint,cancellationToken);
                if(current.MicrosoftDirectory!=state.MicrosoftDirectory)throw Invalid();return current;
            }
            if (state.SourceAdmission is null) return state;
            var source = await RequireSourceAsync(db, targetOrganizationId, state.SourceAdmission.SourceId,
                state.SourceAdmission.SourceVersionId, connectionId, cancellationToken);
            // Re-read current destination authority after checking the source and anchor.
            state = await ArtimationConnectionRuntimeStateReader.LoadAsync(db, targetOrganizationId,
                connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
            VerifyAdmission(state, source);
            return state;
        }
        catch (DbException) { throw Unavailable(); }
    }

    public async Task<ArtimationConnectionAuthorityLease> AcquireAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default)
    {
        ArtimationConnectionRuntimeState state;
        try
        {
            state = await ArtimationConnectionRuntimeStateReader.LoadAsync(db, targetOrganizationId,
                connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
        }
        catch (DbException) { throw Unavailable(); }
        if(state.MicrosoftDirectory is not null)
        {
            var directoryLease=await AcquireDirectoryAsync(db,targetOrganizationId,connectionId,state.MicrosoftDirectory,cancellationToken);
            try
            {
                state=await ArtimationConnectionRuntimeStateReader.LoadAsync(db,targetOrganizationId,connectionId,connectionVersionId,expectedFingerprint,cancellationToken);
                if(state.MicrosoftDirectory!=directoryLease.Admission)throw Invalid();
                return new(state,new DirectoryLeaseFence(directoryLease));
            }
            catch {await directoryLease.DisposeAsync();throw;}
        }
        if (state.SourceAdmission is null) return new(state, null);

        var sourceLease = await AcquireSourceAsync(db, targetOrganizationId,
            state.SourceAdmission.SourceId, state.SourceAdmission.SourceVersionId,
            connectionId, cancellationToken);
        try
        {
            await LockDestinationAsync(db, targetOrganizationId, connectionId, cancellationToken);
            state = await ArtimationConnectionRuntimeStateReader.LoadAsync(db, targetOrganizationId,
                connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
            VerifyAdmission(state, sourceLease.Source);
            return new(state, new SourceLeaseFence(sourceLease));
        }
        catch (DbException)
        {
            await sourceLease.DisposeAsync();
            throw Unavailable();
        }
        catch
        {
            await sourceLease.DisposeAsync();
            throw;
        }
    }

    public async Task<ArtimationConnectionRuntimeState> ReloadAsync(
        Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string? expectedFingerprint = null, CancellationToken cancellationToken = default)
    {
        if (targetOrganizationId == Guid.Empty || connectionId == Guid.Empty || connectionVersionId == Guid.Empty)
            throw Invalid();
        try
        {
            await using (var control = await controlPlanes.OpenAsync(cancellationToken))
                await RequireOrganizationAsync(control.Db, targetOrganizationId, cancellationToken);
            await using var tenant = await runtimeTenants.OpenAsync(targetOrganizationId, cancellationToken);
            return await RequireAsync(tenant.Db, targetOrganizationId, connectionId, connectionVersionId,
                expectedFingerprint, cancellationToken);
        }
        catch (DbException) { throw Unavailable(); }
        catch (InvalidOperationException) { throw Unavailable(); }
    }

    public async Task<ArtimationConnectionApprovedSourceState> RequireSourceAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid sourceId, Guid sourceVersionId,
        Guid destinationConnectionId, CancellationToken cancellationToken = default)
    {
        ValidateIds(targetOrganizationId, sourceId, sourceVersionId);
        try
        {
            await using var control = await controlPlanes.OpenAsync(cancellationToken);
            var snapshot = await ReadSourceAsync(control.Db, targetOrganizationId, sourceId,
                sourceVersionId, cancellationToken);
            var approved = await ReadAnchorAsync(db, snapshot, destinationConnectionId, cancellationToken);
            // Independent fresh reads prevent a previously tracked source/IdP from granting authority.
            var last = await ReadSourceAsync(control.Db, targetOrganizationId, sourceId,
                sourceVersionId, cancellationToken);
            if (!SameSource(snapshot, last)) throw Invalid();
            return approved;
        }
        catch (DbException) { throw Unavailable(); }
    }

    public async Task<ArtimationConnectionSourceAuthorityLease> AcquireSourceAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid sourceId, Guid sourceVersionId,
        Guid destinationConnectionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ValidateIds(targetOrganizationId, sourceId, sourceVersionId);
        RequireSupportedFenceProvider(db);
        // Reject before any mutation. This lease must never commit or roll back a caller transaction.
        if (db.Database.IsRelational() && db.Database.CurrentTransaction is not null)
            throw new ArtimationPolicyException("artimation.connection.source.transaction_conflict",
                "Approved Connection source admission requires an independent tenant transaction.");

        ArtimationConnectionControlPlaneScope? control = null;
        IDbContextTransaction? centralTransaction = null;
        IDbContextTransaction? tenantTransaction = null;
        try
        {
            control = await controlPlanes.OpenAsync(cancellationToken);
            RequireSupportedFenceProvider(control.Db);
            if (control.Db.Database.IsRelational())
            {
                if (control.Db.Database.CurrentTransaction is not null) throw Unavailable();
                centralTransaction = await control.Db.Database.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted, cancellationToken);
            }
            if (db.Database.IsRelational())
                tenantTransaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

            // Separate control-plane context/transaction: never share the capacity lease transaction.
            await LockOrganizationAsync(control.Db, targetOrganizationId, cancellationToken);
            await LockSourceAsync(control.Db, targetOrganizationId, sourceId, cancellationToken);
            var source = await control.Db.ApplicationUserSyncSources.AsNoTracking()
                .SingleOrDefaultAsync(value => value.Id == sourceId &&
                    value.TargetOrganizationId == targetOrganizationId, cancellationToken)
                ?? throw NotFound();
            await LockIdentityProviderAsync(control.Db, targetOrganizationId,
                source.IdentityProviderId, cancellationToken);
            var snapshot = await ReadSourceAsync(control.Db, targetOrganizationId, sourceId,
                sourceVersionId, cancellationToken);
            await LockAdmissionConnectionsAsync(db, targetOrganizationId, snapshot.Version.ConnectionId,
                destinationConnectionId, cancellationToken);
            var approved = await ReadAnchorAsync(db, snapshot, destinationConnectionId, cancellationToken);
            var fence = new OwnedFence(db, control, centralTransaction, tenantTransaction);
            control = null;
            centralTransaction = null;
            tenantTransaction = null;
            return new(approved, fence);
        }
        catch (DbException) { throw Unavailable(); }
        finally
        {
            // On failure only resources created by this operation are rolled back/disposed.
            try { if (tenantTransaction is not null) await tenantTransaction.DisposeAsync(); }
            finally
            {
                try { if (centralTransaction is not null) await centralTransaction.DisposeAsync(); }
                finally { if (control is not null) await control.DisposeAsync(); }
            }
        }
    }

    private static async Task<SourceSnapshot> ReadSourceAsync(
        ArtyDbContext db, Guid target, Guid sourceId, Guid versionId, CancellationToken cancellationToken)
    {
        await RequireOrganizationAsync(db, target, cancellationToken);
        var source = await db.ApplicationUserSyncSources.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == sourceId && value.TargetOrganizationId == target, cancellationToken) ?? throw NotFound();
        var version = await db.ApplicationUserSyncSourceVersions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == versionId && value.SourceId == sourceId && value.TargetOrganizationId == target,
            cancellationToken) ?? throw NotFound();
        if (source.CurrentVersionNumber != version.VersionNumber || !version.IsEnabled ||
            source.ConcurrencyToken == Guid.Empty || source.IdentityProviderId == Guid.Empty ||
            source.EnterpriseApplicationId == Guid.Empty || version.VersionNumber < 1 ||
            version.ConnectionId == Guid.Empty || version.ConnectionVersionId == Guid.Empty ||
            version.DirectoryTenantId == Guid.Empty || version.ServicePrincipalId == Guid.Empty ||
            !ArtimationGovernanceRules.IsSha256(version.RequestFingerprint) ||
            !ArtimationGovernanceRules.IsSha256(version.ConnectionFingerprint) ||
            string.IsNullOrWhiteSpace(version.ApplicationName) || version.ApplicationName.Length > 256)
            throw Invalid();
        var identityProvider = await db.OrganizationIdentityProviders.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == source.IdentityProviderId && value.OrganizationId == target &&
            value.ProviderType == IdentityProviderType.MicrosoftEntra && value.IsEnabled, cancellationToken)
            ?? throw Invalid();
        if (!Guid.TryParse(identityProvider.ExternalTenantId, out var tenant) ||
            tenant != version.DirectoryTenantId || identityProvider.Issuer != version.AuthorityIssuer)
            throw Invalid();
        return new(source, version, identityProvider);
    }

    private static async Task<ArtimationConnectionApprovedSourceState> ReadAnchorAsync(
        TenantDbContext db, SourceSnapshot snapshot, Guid destinationConnectionId, CancellationToken cancellationToken)
    {
        var source = snapshot.Source;
        var version = snapshot.Version;
        if (destinationConnectionId != Guid.Empty && destinationConnectionId == version.ConnectionId)
            throw new ArtimationPolicyException("artimation.connection.source.self_reference",
                "A source cannot publish back into its approved anchor Connection.");
        var anchor = await ArtimationConnectionRuntimeStateReader.LoadAsync(db, source.TargetOrganizationId,
            version.ConnectionId, version.ConnectionVersionId, version.ConnectionFingerprint, cancellationToken);
        if (anchor.SourceAdmission is not null)
            throw new ArtimationPolicyException("artimation.connection.source.chain_denied",
                "Source-admitted Connections cannot serve as source admission anchors.");
        if (anchor.Descriptor.ServiceType != ComplianceMicrosoftRuntimeRules.MicrosoftGraphServiceType ||
            anchor.Draft.AuthenticationMode != ComplianceMicrosoftRuntimeRules.ApplicationOAuthAuthenticationMode ||
            string.IsNullOrWhiteSpace(anchor.Draft.CredentialReference)) throw Invalid();

        ComplianceMicrosoftCloudProfile cloud;
        ComplianceMicrosoftConnectionMetadata metadata;
        try
        {
            cloud = ComplianceMicrosoftRuntimeRules.ResolveCloud(anchor.Draft.CloudEnvironment);
            metadata = ComplianceMicrosoftConnectionTenantService.ParseMetadata(anchor.Draft.MetadataJson);
        }
        catch (ComplianceMicrosoftRuntimeException) { throw Invalid(); }
        var canonicalIssuer = $"{cloud.AuthorityRoot.AbsoluteUri.TrimEnd('/')}/{version.DirectoryTenantId:D}/v2.0";
        if (metadata.DirectoryTenantId != version.DirectoryTenantId || metadata.ClientId == Guid.Empty ||
            version.AuthorityIssuer != canonicalIssuer || snapshot.IdentityProvider.Issuer != canonicalIssuer ||
            !anchor.Draft.ApprovedHosts.Contains(cloud.GraphRoot.Host, StringComparer.OrdinalIgnoreCase) ||
            !anchor.Draft.ApprovedHosts.Contains(cloud.AuthorityRoot.Host, StringComparer.OrdinalIgnoreCase))
            throw Invalid();
        var admission = new ArtimationConnectionSourceAdmission(
            ArtimationConnectionSourceMetadata.SchemaVersion, ArtimationConnectionSourceMetadata.Kind,
            source.TargetOrganizationId, source.Id, version.Id, version.VersionNumber,
            source.ConcurrencyToken, version.RequestFingerprint, source.IdentityProviderId,
            source.EnterpriseApplicationId, version.ServicePrincipalId, metadata.DirectoryTenantId,
            metadata.ClientId, cloud.CloudEnvironment, canonicalIssuer,
            version.ConnectionId, version.ConnectionVersionId, version.ConnectionFingerprint);
        var approved = new ArtimationConnectionApprovedSourceState(version.ApplicationName, admission, anchor);
        // Validates duplicate/ambiguous identities and preserves all exact approved metadata and policy.
        _ = approved.ToDraft();
        return approved;
    }

    private static void VerifyAdmission(
        ArtimationConnectionRuntimeState state, ArtimationConnectionApprovedSourceState source)
    {
        if (state.SourceAdmission != source.Admission ||
            state.Descriptor.TargetOrganizationId != source.Admission.TargetOrganizationId ||
            state.Descriptor.ServiceType != ComplianceMicrosoftRuntimeRules.MicrosoftGraphServiceType ||
            ArtimationFingerprint.ComputeConnection(state.Descriptor.ServiceType, source.ToDraft()) !=
                state.Descriptor.Fingerprint)
            throw Invalid();
    }

    private static bool SameSource(SourceSnapshot first, SourceSnapshot last) =>
        first.Source.ConcurrencyToken == last.Source.ConcurrencyToken &&
        first.Source.CurrentVersionNumber == last.Source.CurrentVersionNumber &&
        first.Source.IdentityProviderId == last.Source.IdentityProviderId &&
        first.Source.EnterpriseApplicationId == last.Source.EnterpriseApplicationId &&
        first.Version.Id == last.Version.Id && first.Version.RequestFingerprint == last.Version.RequestFingerprint &&
        first.IdentityProvider.Issuer == last.IdentityProvider.Issuer &&
        first.IdentityProvider.ExternalTenantId == last.IdentityProvider.ExternalTenantId;

    private static async Task RequireOrganizationAsync(ArtyDbContext db, Guid target, CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AsNoTracking().AnyAsync(value => value.Id == target && value.IsActive,
            cancellationToken)) throw Invalid();
    }

    private static async Task LockOrganizationAsync(ArtyDbContext db, Guid target, CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational()) return;
        _ = await db.Organizations.FromSqlInterpolated(
            $"SELECT * FROM organizations WHERE \"Id\" = {target} FOR SHARE")
            .AsNoTracking().ToListAsync(cancellationToken);
    }

    private static async Task LockSourceAsync(ArtyDbContext db, Guid target, Guid sourceId, CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational()) return;
        _ = await db.ApplicationUserSyncSources.FromSqlInterpolated(
            $"SELECT * FROM application_user_sync_sources WHERE \"Id\" = {sourceId} AND \"TargetOrganizationId\" = {target} FOR SHARE")
            .AsNoTracking().ToListAsync(cancellationToken);
    }

    private static async Task LockIdentityProviderAsync(ArtyDbContext db, Guid target, Guid idpId, CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational()) return;
        _ = await db.OrganizationIdentityProviders.FromSqlInterpolated(
            $"SELECT * FROM organization_identity_providers WHERE \"Id\" = {idpId} AND \"OrganizationId\" = {target} FOR SHARE")
            .AsNoTracking().ToListAsync(cancellationToken);
    }

    private static async Task LockAdmissionConnectionsAsync(TenantDbContext db, Guid target,
        Guid anchorId, Guid destinationId, CancellationToken cancellationToken)
    {
        if (anchorId == destinationId)
            throw new ArtimationPolicyException("artimation.connection.source.self_reference",
                "A source cannot publish back into its approved anchor Connection.");
        // Stable lock order also prevents two legacy anchors being simultaneously republished
        // from each other's approved sources from creating a tenant row-lock cycle.
        var ids = destinationId == Guid.Empty ? new[] { anchorId } : new[] { anchorId, destinationId }.Order().ToArray();
        foreach (var id in ids)
        {
            if (id == destinationId) await LockDestinationAsync(db, target, id, cancellationToken);
            else await LockConnectionAsync(db, target, id, cancellationToken);
        }
    }
    private static async Task LockConnectionAsync(TenantDbContext db, Guid target, Guid connectionId, CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational()) return;
        RequireSupportedFenceProvider(db);
        if (db.Database.CurrentTransaction is null) throw Unavailable();
        _ = await db.ArtimationConnections.FromSqlInterpolated(
            $"SELECT * FROM artimation_connections WHERE \"Id\" = {connectionId} AND \"TargetOrganizationId\" = {target} FOR SHARE")
            .AsNoTracking().ToListAsync(cancellationToken);
    }

    private static async Task LockDestinationAsync(TenantDbContext db, Guid target, Guid connectionId, CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational()) return;
        RequireSupportedFenceProvider(db);
        if (db.Database.CurrentTransaction is null) throw Unavailable();
        // Journal settlement updates this row's concurrency token. UPDATE avoids SHARE-to-UPDATE
        // upgrade deadlocks between simultaneous admitted settlements on one Connection.
        _ = await db.ArtimationConnections.FromSqlInterpolated(
            $"SELECT * FROM artimation_connections WHERE \"Id\" = {connectionId} AND \"TargetOrganizationId\" = {target} FOR UPDATE")
            .AsNoTracking().ToListAsync(cancellationToken);
    }
    private static void RequireSupportedFenceProvider(DbContext db)
    {
        if (db.Database.IsRelational() && !db.Database.IsNpgsql()) throw Unavailable();
    }

    private static void ValidateIds(Guid target, Guid source, Guid version)
    {
        if (target == Guid.Empty || source == Guid.Empty || version == Guid.Empty) throw Invalid();
    }

    private static ArtimationPolicyException Invalid() => new("artimation.connection.source.not_current",
        "Approved Connection source authority is not current or does not match its immutable policy.");
    private static ArtimationNotFoundException NotFound() => new("Approved Connection source was not found in this Target Organization.");
    private static ArtimationConnectionAuthorityUnavailableException Unavailable() => new();
    private sealed record SourceSnapshot(ApplicationUserSyncSource Source,
        ApplicationUserSyncSourceVersion Version, OrganizationIdentityProvider IdentityProvider);

    private sealed class SourceLeaseFence(ArtimationConnectionSourceAuthorityLease lease) : IArtimationConnectionAuthorityFence
    {
        public bool OwnsTenantTransaction => lease.OwnsTenantTransaction;
        public Task CommitAsync(CancellationToken cancellationToken) => lease.CommitAsync(cancellationToken);
        public ValueTask DisposeAsync() => lease.DisposeAsync();
    }

    private sealed class OwnedFence(
        TenantDbContext tenantDb,
        ArtimationConnectionControlPlaneScope control,
        IDbContextTransaction? centralTransaction,
        IDbContextTransaction? tenantTransaction) : IArtimationConnectionAuthorityFence
    {
        private bool _committed;
        private bool _disposed;
        public bool OwnsTenantTransaction => tenantTransaction is not null;
        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_committed) return;
            try
            {
                if (tenantTransaction is not null) await tenantTransaction.CommitAsync(cancellationToken);
                _committed = true;
                // Source/IdP/Organization share locks deliberately remain held until DisposeAsync.
            }
            catch (DbException) { throw Unavailable(); }
        }
        public async ValueTask DisposeAsync()
        {
            if (_disposed) return;
            _disposed = true;
            if (!_committed) tenantDb.ChangeTracker.Clear();
            try { if (tenantTransaction is not null) await tenantTransaction.DisposeAsync(); }
            finally
            {
                try { if (centralTransaction is not null) await centralTransaction.DisposeAsync(); }
                finally { await control.DisposeAsync(); }
            }
        }
    }
}