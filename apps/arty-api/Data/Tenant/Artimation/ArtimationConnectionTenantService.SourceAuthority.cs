using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationConnectionTenantService
{
    private async Task<IArtimationConnectionOperationLease?> AcquireActivationAuthorityAsync(
        ArtimationConnection connection, string requestedStatus, Guid expectedToken, CancellationToken cancellationToken)
    {
        if (requestedStatus != ArtimationConnectionStatuses.Active) return null;
        var version = await _db.ArtimationConnectionVersions.AsNoTracking()
            .SingleOrDefaultAsync(value => value.ArtimationConnectionId == connection.Id &&
                value.VersionNumber == connection.CurrentPublishedVersionNumber, cancellationToken)
            ?? throw new ArtimationNotFoundException("Current Connection version was not found.");
        var draft = ReadVerifiedDraft(connection, version);
        var directory = ArtimationMicrosoftDirectoryMetadata.Read(draft.MetadataJson);
        if(directory is not null)
        {
            if(_connectionAuthority is not IArtimationMicrosoftDirectoryAuthority directoryAuthority)
                throw new ArtimationConnectionAuthorityUnavailableException();
            var directoryLease=await directoryAuthority.AcquireDirectoryAsync(_db,connection.TargetOrganizationId,connection.Id,directory,cancellationToken);
            try
            {
                await _db.Entry(connection).ReloadAsync(cancellationToken);
                if(_db.Entry(connection).State==EntityState.Detached)throw new ArtimationNotFoundException("Connection was not found in this Target Organization.");
                EnsureToken(connection.ConcurrencyToken,expectedToken);
                return directoryLease;
            }
            catch{await directoryLease.DisposeAsync();throw;}
        }
        var admission = ArtimationConnectionSourceMetadata.Read(draft.MetadataJson);
        if (admission is null) return null;
        if (connection.ServiceType != "microsoft.graph" || _db.ChangeTracker.HasChanges())
            throw new ArtimationPolicyException("artimation.connection.source.not_current",
                "Connection activation does not match its current approved source policy.");
        if (_connectionAuthority is not IArtimationConnectionSourceAdmissionAuthority sourceAuthority)
            throw new ArtimationConnectionAuthorityUnavailableException();
        var lease = await sourceAuthority.AcquireSourceAsync(_db, connection.TargetOrganizationId,
            admission.SourceId, admission.SourceVersionId, connection.Id, cancellationToken);
        try
        {
            await _db.Entry(connection).ReloadAsync(cancellationToken);
            if (_db.Entry(connection).State == EntityState.Detached)
                throw new ArtimationNotFoundException("Connection was not found in this Target Organization.");
            EnsureToken(connection.ConcurrencyToken, expectedToken);
            if (connection.TargetOrganizationId != admission.TargetOrganizationId ||
                connection.ServiceType != "microsoft.graph" || connection.Status == ArtimationConnectionStatuses.Retired)
                throw new ArtimationPolicyException("artimation.connection.source.not_current",
                    "Connection activation does not match its current approved source policy.");
            version = await _db.ArtimationConnectionVersions.AsNoTracking().SingleOrDefaultAsync(value =>
                value.ArtimationConnectionId == connection.Id &&
                value.VersionNumber == connection.CurrentPublishedVersionNumber, cancellationToken)
                ?? throw new ArtimationNotFoundException("Current Connection version was not found.");
            admission = ArtimationConnectionSourceMetadata.Read(ReadVerifiedDraft(connection, version).MetadataJson);
            var approvedDraft = ArtimationGovernanceRules.NormalizeConnectionDraft(connection.ServiceType, lease.Source.ToDraft());
            if (admission is null || admission != lease.Source.Admission ||
                admission.TargetOrganizationId != connection.TargetOrganizationId ||
                ArtimationFingerprint.ComputeConnection(connection.ServiceType, approvedDraft) != version.Fingerprint)
                throw new ArtimationPolicyException("artimation.connection.source.not_current",
                    "Connection activation does not match its current approved source policy.");
            return lease;
        }
        catch
        {
            await lease.DisposeAsync();
            throw;
        }
    }
}