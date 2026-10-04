using System.Data;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

internal sealed class ArtimationBatchOwnerAuthorityLease(ArtyDbContext db, ArtimationStoredActorAuthorityLease authority) : IAsyncDisposable
{
    internal ArtyDbContext Db => db;
    internal ActiveSecurityContext Context => authority.Context;
    internal Task RequireForCommitAsync(CancellationToken token) => authority.RequireForCommitAsync(token);
    internal Task CommitAsync(CancellationToken token) => db.Database.CurrentTransaction?.CommitAsync(token) ?? Task.CompletedTask;
    public ValueTask DisposeAsync() => authority.DisposeAsync();
}

public sealed partial class ArtimationStoredActorAuthority
{
    internal async Task<ArtimationBatchOwnerAuthorityLease> AcquireBatchOwnerAsync(Guid owner, Guid user, CancellationToken token)
    {
        var resources = new List<IAsyncDisposable>();
        try
        {
            var control=await controlPlanes.OpenAsync(token); resources.Add(control); var db=control.Db;
            ArtimationRunAdmissionFences.RequireProvider(db);
            if(db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null) throw Unavailable();
            if(db.Database.IsRelational()) resources.Add(await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token));
            await ArtimationRunAdmissionFences.LockAsync<Organization>(db,owner,token);
            await LockStringIdAsync<User>(db,user.ToString("D"),token);
            var pins=new StoredActorPins(user,owner,owner,null,null,nameof(AccessPath.DirectMember),null,null);
            var snapshot=await ReadAuthorityAsync(db,pins,c=>ArtimationRunBatchRules.RequireOwner(c,owner,user),null,true,token);
            async Task Require(CancellationToken ct)
            {
                if(db.Database.IsRelational() && db.Database.CurrentTransaction is null) throw Unavailable();
                await ReadAuthorityAsync(db,pins,c=>ArtimationRunBatchRules.RequireOwner(c,owner,user),snapshot,false,ct);
            }
            var lease=new ArtimationStoredActorAuthorityLease(snapshot.Context,resources.ToArray(),Require); resources.Clear();
            return new(db,lease);
        }
        finally { foreach(var resource in resources.AsEnumerable().Reverse()) await resource.DisposeAsync(); }
    }

    internal async Task<ArtimationStoredActorAuthorityLease> AcquireBatchChildAsync(ArtimationRunBatch expectedBatch,
        ArtimationRunBatchItem expectedItem, bool requiresScript, ArtimationConnectionAuthorityLease connection,
        ArtimationPublishedRecipeAdmissionLease publication, CancellationToken token)
    {
        var resources=new List<IAsyncDisposable>();
        try
        {
            var control=await controlPlanes.OpenAsync(token); resources.Add(control); var db=control.Db;
            ArtimationRunAdmissionFences.RequireProvider(db);
            if(db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null) throw Unavailable();
            if(db.Database.IsRelational()) resources.Add(await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token));
            await ArtimationRunAdmissionFences.LockAsync<ArtimationRunBatch>(db,expectedBatch.Id,token);
            var batch=await db.ArtimationRunBatches.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==expectedBatch.Id,token)??throw ArtimationRunBatchRules.Conflict();
            var items=await db.ArtimationRunBatchItems.AsNoTracking().Where(x=>x.BatchId==batch.Id).OrderBy(x=>x.Ordinal).ToArrayAsync(token);
            ArtimationRunBatchRules.RequireSeal(batch,items);
            var item=items.SingleOrDefault(x=>x.Id==expectedItem.Id)??throw ArtimationRunBatchRules.Conflict();
            if(batch.CancelledAtUtc.HasValue || batch.Fingerprint!=expectedBatch.Fingerprint || item.Fingerprint!=expectedItem.Fingerprint ||
                item.TargetOrganizationId!=connection.State.Descriptor.TargetOrganizationId) throw Denied();
            await RequireOrganizationAsync(db,batch.OwnerOrganizationId,connection,publication,token);
            if(item.TargetOrganizationId!=batch.OwnerOrganizationId) await RequireOrganizationAsync(db,item.TargetOrganizationId,connection,publication,token);
            await LockStringIdAsync<User>(db,batch.RequestedByUserId.ToString("D"),token);
            var ownerPins=new StoredActorPins(batch.RequestedByUserId,batch.OwnerOrganizationId,batch.OwnerOrganizationId,null,null,nameof(AccessPath.DirectMember),null,null);
            var owner=await ReadAuthorityAsync(db,ownerPins,c=>ArtimationRunBatchRules.RequireOwner(c,batch.OwnerOrganizationId,batch.RequestedByUserId),null,true,token);
            var childPins=new StoredActorPins(batch.RequestedByUserId,batch.OwnerOrganizationId,item.TargetOrganizationId,item.AssessmentId,
                item.AuthorizerAssessmentId,item.AccessPath,item.Designation,item.AccessGrantId);
            void RequireChild(ActiveSecurityContext c) => ArtimationRunAdmissionAuthority.Require(c,item.TargetOrganizationId,item.AssessmentId,requiresScript);
            var child=await ReadAuthorityAsync(db,childPins,RequireChild,null,true,token);
            async Task Require(CancellationToken ct)
            {
                if(db.Database.IsRelational() && db.Database.CurrentTransaction is null) throw Unavailable();
                await ReadAuthorityAsync(db,ownerPins,c=>ArtimationRunBatchRules.RequireOwner(c,batch.OwnerOrganizationId,batch.RequestedByUserId),owner,false,ct);
                await ReadAuthorityAsync(db,childPins,RequireChild,child,false,ct);
                ct.ThrowIfCancellationRequested();
            }
            var lease=new ArtimationStoredActorAuthorityLease(child.Context,resources.ToArray(),Require);resources.Clear();return lease;
        }
        finally { foreach(var resource in resources.AsEnumerable().Reverse()) await resource.DisposeAsync(); }
    }

    internal async Task<(string AccessPath,string? Designation,Guid? GrantId,Guid? AssessmentId)> SelectBatchChildAsync(
        ArtyDbContext db,Guid owner,Guid user,ArtimationRunBatchSelection selection,CancellationToken token)
    {
        if(selection.TargetOrganizationId==owner) return(nameof(AccessPath.DirectMember),null,null,null);
        var now=clock.GetUtcNow().UtcDateTime; var userId=user.ToString("D");
        var candidates=await db.ThirdPartyAccessGrants.AsNoTracking().Where(g=>g.UserId==userId && g.ActorOrganizationId==owner &&
            g.TargetOrganizationId==selection.TargetOrganizationId && g.AccessPath==AccessPath.ProviderDelegated && g.IsActive &&
            !g.RevokedAtUtc.HasValue && g.EffectiveFromUtc<=now && (!g.ExpiresAtUtc.HasValue || g.ExpiresAtUtc>now) &&
            (!g.AssessmentId.HasValue || g.AssessmentId==selection.AssessmentId)).OrderBy(g=>g.Id).Take(2).ToArrayAsync(token);
        // Pin one exact original delegation. Later grant replacement never silently switches authority.
        if(candidates.Length!=1) throw Denied();
        var grant=candidates[0];
        var pins=new StoredActorPins(user,owner,selection.TargetOrganizationId,selection.AssessmentId,grant.AssessmentId,
            nameof(AccessPath.ProviderDelegated),grant.Designation?.ToString(),grant.Id);
        await ArtimationRunAdmissionFences.LockAsync<Organization>(db,selection.TargetOrganizationId,token);
        await ReadAuthorityAsync(db,pins,c=>ArtimationRunAdmissionAuthority.Require(c,selection.TargetOrganizationId,selection.AssessmentId),null,true,token);
        return(pins.AccessPath,pins.Designation,pins.AccessGrantId,pins.AuthorizerAssessmentId);
    }
}
