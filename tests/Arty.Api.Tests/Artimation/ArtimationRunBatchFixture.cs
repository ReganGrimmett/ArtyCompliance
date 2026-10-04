using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationRunBatchFixture : IAsyncDisposable
{
    internal ArtimationStoredActorAuthorityFixture Creator {get;}
    internal Guid Owner=>Creator.Current.ActorOrganizationId!.Value;
    internal Guid Target=>Creator.Source.Target;
    internal ActiveSecurityContext Current=>Creator.Current with {TargetOrganizationId=Owner,ActorOrganizationId=Owner,AccessPath=AccessPath.DirectMember,
        AccessGrantId=null,Designation=null,AssessmentId=null,Permissions=new HashSet<string>{ArtyPermissions.Artimation.Collection.BulkCollect,
            ArtyPermissions.Artimation.Collection.Collect,ArtyPermissions.Artimation.Automation.View}};
    internal ArtimationRunBatchSelection Selection=>new(Target,Creator.Management.Manual.Artifact.ArtifactDefinitionId,
        Creator.Management.Manual.Artifact.VersionId,Creator.Management.Manual.Connection.ConnectionId,Creator.Management.Manual.Connection.ConnectionVersionId);
    internal ArtimationRunAdmissionService Admission=>new(Creator.Source.Authority,new ArtimationPublishedRecipeAdmissionResolver(Creator.Source.Control,
        new ArtimationRunScheduleManagementFixture.Scopes(Creator.Management)),new ArtimationJobTenantService(Creator.Source.Authority),Creator.Authority,Creator.Time);
    internal ArtimationRunBatchService Service=>new(Creator.Source.Control,Creator.Source.Tenants,Creator.Authority,Admission,Creator.Time);
    internal ArtimationRunScheduleWorkerOptions Options=>new(){TargetsPerSweep=4};
    private ArtimationRunBatchFixture(ArtimationStoredActorAuthorityFixture creator)=>Creator=creator;
    internal static async Task<ArtimationRunBatchFixture> CreateAsync()
    {
        var f=new ArtimationRunBatchFixture(await ArtimationStoredActorAuthorityFixture.CreateAsync(delegated:true,providerRecipe:true));
        await using var db=f.Creator.Source.OpenControl();var member=await db.OrganizationMemberships.SingleAsync(x=>x.Id==f.Creator.MembershipId);
        foreach(var name in f.Current.Permissions)
        {
            var permission=await db.Permissions.SingleOrDefaultAsync(x=>x.Name==name);
            if(permission is null){permission=new Permission{Name=name,Module="Artimation",Description="Synthetic batch owner"};db.Add(permission);}
            db.RolePermissions.Add(new RolePermission{RoleId=member.RoleId,PermissionId=permission.Id});
        }
        await db.SaveChangesAsync();return f;
    }
    internal Task<ArtimationRunBatchState> CreateBatchAsync(string key="bulk-acceptance",params ArtimationRunBatchSelection[] additional)=>
        Service.CreateAsync(Owner,new(key,new[]{Selection}.Concat(additional).ToArray()),Current);
    internal async Task<(ArtimationRunBatch Batch,ArtimationRunBatchItem Item)> ReadAsync(Guid batchId)
    {await using var db=Creator.Source.OpenControl();return(await db.ArtimationRunBatches.AsNoTracking().SingleAsync(x=>x.Id==batchId),
        await db.ArtimationRunBatchItems.AsNoTracking().SingleAsync(x=>x.BatchId==batchId && x.TargetOrganizationId==Target));}
    internal async Task AddForeignGrantAsync()
    {
        await using var db=Creator.Source.OpenControl();var relation=new OrganizationRelationship{SourceOrganizationId=Owner,TargetOrganizationId=Creator.Source.ForeignTarget,
            RelationshipType=OrganizationRelationshipType.ProviderClient,EffectiveFromUtc=Creator.Time.Now.UtcDateTime.AddDays(-1),ExpiresAtUtc=Creator.Time.Now.UtcDateTime.AddDays(1)};
        db.Add(relation);db.Add(new ThirdPartyAccessGrant{UserId=Current.UserId.ToString("D"),ActorOrganizationId=Owner,TargetOrganizationId=Creator.Source.ForeignTarget,
            RoleId=Creator.RoleId,AccessPath=AccessPath.ProviderDelegated,Designation=AccessDesignation.Consultant,OrganizationRelationshipId=relation.Id,
            EffectiveFromUtc=Creator.Time.Now.UtcDateTime.AddDays(-1),ExpiresAtUtc=Creator.Time.Now.UtcDateTime.AddDays(1)});await db.SaveChangesAsync();
    }
    internal async Task AssertRunsAsync(int count)
    {await using var db=Creator.Source.Open();Assert.Equal(count,await db.ArtimationJobs.CountAsync());Assert.Equal(count,await db.ArtimationRunAdmissions.CountAsync());
        Assert.Equal(count,await db.ArtimationRunBatchIntents.CountAsync());Assert.Equal(count,await db.ArtimationExecutionBindings.CountAsync());}
    public ValueTask DisposeAsync()=>Creator.DisposeAsync();
}
