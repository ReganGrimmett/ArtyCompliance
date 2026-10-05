using System.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationStoredActorAuthority
{
    internal async Task<ArtimationStoredActorAuthorityLease> AcquireRecipeTestOwnerAsync(
        Guid owner,Guid user,IReadOnlySet<string> actionPermissions,ArtimationConnectionAuthorityLease connection,CancellationToken token)
    {
        if(owner==Guid.Empty||user==Guid.Empty||connection.State.Descriptor.TargetOrganizationId!=owner)throw Denied();
        var resources=new List<IAsyncDisposable>();
        try {
            var control=await controlPlanes.OpenAsync(token);resources.Add(control);var db=control.Db;
            ArtimationRunAdmissionFences.RequireProvider(db);
            if(db.ChangeTracker.HasChanges()||db.Database.CurrentTransaction is not null||System.Transactions.Transaction.Current is not null)throw Unavailable();
            if(db.Database.IsRelational())resources.Add(await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token));
            if(!connection.HoldsTargetOrganizationFence)await ArtimationRunAdmissionFences.LockAsync<Organization>(db,owner,token);
            await LockStringIdAsync<User>(db,user.ToString("D"),token);
            var pins=new StoredActorPins(user,owner,owner,null,null,nameof(AccessPath.DirectMember),null,null);
            void Require(ActiveSecurityContext current) {
                _=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,P.Validation.Test);
                if(current.UserId!=user||actionPermissions.Any(permission=>!current.HasPermission(permission)))throw Denied();
            }
            if(!await db.Organizations.AsNoTracking().AnyAsync(x=>x.Id==owner&&x.IsActive,token))throw Denied();
            var snapshot=await ReadAuthorityAsync(db,pins,Require,null,true,token);
            async Task Recheck(CancellationToken ct) {
                if(db.Database.IsRelational()&&db.Database.CurrentTransaction is null)throw Unavailable();
                if(!await db.Organizations.AsNoTracking().AnyAsync(x=>x.Id==owner&&x.IsActive,ct))throw Denied();
                await ReadAuthorityAsync(db,pins,Require,snapshot,false,ct);
            }
            var lease=new ArtimationStoredActorAuthorityLease(snapshot.Context,resources.ToArray(),Recheck);resources.Clear();return lease;
        }
        catch(System.Data.Common.DbException){throw Unavailable();}
        finally {foreach(var resource in resources.AsEnumerable().Reverse())await resource.DisposeAsync();}
    }
}