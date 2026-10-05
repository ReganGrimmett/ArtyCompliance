using System.Data;
using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationConnectionExecutionAuthority
{
    public async Task RequireDirectoryAsync(ArtimationConnectionRuntimeState state,CancellationToken ct=default)
    {
        var expected=state.MicrosoftDirectory??throw Invalid();
        ArtimationMicrosoftDirectoryMetadata.RequireDraft(state.Descriptor.ServiceType,state.Draft,expected);
        try
        {
            await using var control=await controlPlanes.OpenAsync(ct);
            var current=await ReadDirectoryAsync(control.Db,expected.TargetOrganizationId,expected.IdentityProviderId,ct,expected.SchemaVersion);
            if(current!=expected || state.Descriptor.TargetOrganizationId!=expected.TargetOrganizationId)throw Invalid();
        }
        catch(DbException){throw Unavailable();}
    }
    public async Task<ArtimationMicrosoftDirectoryAuthorityLease> AcquireDirectoryAsync(TenantDbContext db,Guid targetOrganizationId,
        Guid connectionId,ArtimationMicrosoftDirectoryAdmission? expected=null,CancellationToken cancellationToken=default)
    {
        if(targetOrganizationId==Guid.Empty || connectionId==Guid.Empty || db.ChangeTracker.HasChanges())throw Invalid();
        RequireSupportedFenceProvider(db);
        if(db.Database.IsRelational() && db.Database.CurrentTransaction is not null)throw new ArtimationPolicyException("artimation.connection.directory.transaction_conflict","Microsoft directory admission requires an independent tenant transaction.");
        ArtimationConnectionControlPlaneScope? control=null;IDbContextTransaction? centralTransaction=null;IDbContextTransaction? tenantTransaction=null;
        try
        {
            control=await controlPlanes.OpenAsync(cancellationToken);RequireSupportedFenceProvider(control.Db);
            if(control.Db.Database.IsRelational())
            {
                if(control.Db.Database.CurrentTransaction is not null)throw Unavailable();
                centralTransaction=await control.Db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,cancellationToken);
            }
            if(db.Database.IsRelational())tenantTransaction=await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,cancellationToken);
            await LockOrganizationAsync(control.Db,targetOrganizationId,cancellationToken);
            var admission=await ReadDirectoryAsync(control.Db,targetOrganizationId,expected?.IdentityProviderId,cancellationToken,expected?.SchemaVersion ?? ArtimationMicrosoftDirectoryMetadata.CurrentSchemaVersion);
            await LockIdentityProviderAsync(control.Db,targetOrganizationId,admission.IdentityProviderId,cancellationToken);
            admission=await ReadDirectoryAsync(control.Db,targetOrganizationId,admission.IdentityProviderId,cancellationToken,admission.SchemaVersion);
            if(expected is not null && admission!=expected)throw Invalid();
            await LockDestinationAsync(db,targetOrganizationId,connectionId,cancellationToken);
            var connection=await db.ArtimationConnections.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==connectionId && x.TargetOrganizationId==targetOrganizationId,cancellationToken)??throw NotFound();
            if(connection.Status==ArtimationConnectionStatuses.Retired || connection.ServiceType!=ArtimationMicrosoftDirectoryMetadata.ServiceType)throw Invalid();
            if(expected is not null)
            {
                var version=await db.ArtimationConnectionVersions.AsNoTracking().SingleOrDefaultAsync(x=>x.ArtimationConnectionId==connectionId && x.VersionNumber==connection.CurrentPublishedVersionNumber,cancellationToken)??throw Invalid();
                var draft=ArtimationConnectionTenantService.ReadVerifiedDraft(connection,version);
                if(ArtimationMicrosoftDirectoryMetadata.Read(draft.MetadataJson)!=expected)throw Invalid();
                ArtimationMicrosoftDirectoryMetadata.RequireDraft(connection.ServiceType,draft,expected);
            }
            var fence=new OwnedFence(db,control,centralTransaction,tenantTransaction);
            control=null;centralTransaction=null;tenantTransaction=null;return new(admission,fence);
        }
        catch(DbException){throw Unavailable();}
        finally
        {
            try{if(tenantTransaction is not null)await tenantTransaction.DisposeAsync();}
            finally{try{if(centralTransaction is not null)await centralTransaction.DisposeAsync();}finally{if(control is not null)await control.DisposeAsync();}}
        }
    }
    private static async Task<ArtimationMicrosoftDirectoryAdmission> ReadDirectoryAsync(ArtyDbContext db,Guid target,Guid? selected,CancellationToken ct,int schemaVersion)
    {
        await RequireOrganizationAsync(db,target,ct);
        var candidates=await db.OrganizationIdentityProviders.AsNoTracking().Where(x=>x.OrganizationId==target && x.IsEnabled &&
            x.ProviderType==IdentityProviderType.MicrosoftEntra && (!selected.HasValue || x.Id==selected.Value)).Take(2).ToArrayAsync(ct);
        if(candidates.Length!=1)throw Invalid();var provider=candidates[0];
        if(!Guid.TryParse(provider.ExternalTenantId,out var directory) || directory==Guid.Empty)throw Invalid();
        var snapshot=Arty.Application.Artimation.ArtimationFingerprint.ComputeObject(new{provider.Id,provider.OrganizationId,provider.ProviderType,
            provider.Issuer,provider.ExternalTenantId,provider.IsEnabled,provider.RequireSso,provider.CreatedAtUtc,provider.UpdatedAtUtc});
        var admission=new ArtimationMicrosoftDirectoryAdmission(schemaVersion,target,provider.Id,directory,"Commercial",provider.Issuer,snapshot);
        ArtimationMicrosoftDirectoryMetadata.Require(admission);return admission;
    }
    private sealed class DirectoryLeaseFence(ArtimationMicrosoftDirectoryAuthorityLease lease):IArtimationConnectionAuthorityFence
    {
        public bool OwnsTenantTransaction=>lease.OwnsTenantTransaction;
        public Task CommitAsync(CancellationToken ct)=>lease.CommitAsync(ct);
        public ValueTask DisposeAsync()=>lease.DisposeAsync();
    }
}