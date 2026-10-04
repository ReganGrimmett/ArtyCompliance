using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed record BatchSubject(ActorSubject Actor,ActiveSecurityContext Owner,OccurrenceClock Clock,Guid OwnerRoleId);
    private static Task RunBatchAsync(Func<Fixture,BatchSubject,CancellationToken,Task> test)=>RunActorReaderAsync(async(f,subject,ct)=>
    {
        var batch=await SeedBatchAsync(f,subject,ct);await test(f,batch,ct);
    });
    private static async Task<BatchSubject> SeedBatchAsync(Fixture f,ActorSubject subject,CancellationToken ct)
    {
        await using var db=f.OpenActorControl();
        var audit=db.Model.FindEntityType(typeof(SecurityAuditEvent))!;var store=StoreObjectIdentifier.Table(audit.GetTableName()!,audit.GetSchema());
        var columns=audit.GetProperties().Select(p=>WorkerQuote(p.GetColumnName(store)!)+" "+(p.GetColumnType()??p.GetRelationalTypeMapping().StoreType)+(p.IsNullable?"":" NOT NULL")).ToList();
        columns.Add("PRIMARY KEY (\"Id\")");await db.Database.ExecuteSqlRawAsync("CREATE TABLE "+WorkerQuote(store.Name)+" ("+string.Join(",",columns)+")",ct);
        var assembly=db.GetService<IMigrationsAssembly>();var migration=assembly.CreateMigration(Assert.Single(assembly.Migrations,x=>x.Key.EndsWith("_Step241GRunBatchManifest")).Value,db.Database.ProviderName!);
        foreach(var command in db.GetService<IMigrationsSqlGenerator>().Generate(migration.UpOperations,db.GetService<IDesignTimeModel>().Model))await db.Database.ExecuteSqlRawAsync(command.CommandText.Replace("{","{{").Replace("}","}}"),ct);
        var member=await db.OrganizationMemberships.SingleAsync(x=>x.Id==subject.MembershipId,ct);
        var permissions=new[]{ArtyPermissions.Artimation.Collection.BulkCollect,ArtyPermissions.Artimation.Collection.Collect,ArtyPermissions.Artimation.Automation.View};
        foreach(var name in permissions)
        {
            var permission=await db.Permissions.SingleOrDefaultAsync(x=>x.Name==name,ct);
            if(permission is null){permission=new Permission{Name=name,Module="Artimation",Description="Synthetic batch owner"};db.Add(permission);}
            db.Add(new RolePermission{RoleId=member.RoleId,PermissionId=permission.Id});
        }
        await db.SaveChangesAsync(ct);
        return new(subject,subject.Current with{TargetOrganizationId=f.ActorOrganizationId,ActorOrganizationId=f.ActorOrganizationId,AccessPath=AccessPath.DirectMember,
            AccessGrantId=null,Designation=null,AssessmentId=null,Permissions=permissions.ToHashSet()},new(),member.RoleId);
    }
    private static ArtimationRunBatchSelection BatchSelection(Fixture f)=>new(f.Target,f.ArtifactId,f.ArtifactVersionId,f.RuntimeId,f.RuntimeVersionId,
        MaxAttempts:2,RetryBaseDelaySeconds:5,TimeoutSeconds:120);
    private static ArtimationRunBatchService BatchService(Fixture f,BatchSubject subject,IArtimationConnectionRuntimeTenantScopeFactory? tenants=null,
        IArtimationPublishedRecipeAdmissionResolver? publications=null)
    {
        var scopes=tenants??f.RuntimeTenants;var source=new ArtimationConnectionExecutionAuthority(f.ControlPlanes,scopes);
        var actors=new ArtimationStoredActorAuthority(f.ControlPlanes,subject.Clock);
        var admission=new ArtimationRunAdmissionService(source,publications??new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes,scopes),new(source),actors,subject.Clock);
        return new(f.ControlPlanes,scopes,actors,admission,subject.Clock);
    }
    private static async Task<(ArtimationRunBatch Batch,ArtimationRunBatchItem Item)> ReadBatchAsync(Fixture f,Guid id,CancellationToken ct)
    {await using var db=f.OpenActorControl();return(await db.ArtimationRunBatches.AsNoTracking().SingleAsync(x=>x.Id==id,ct),
        await db.ArtimationRunBatchItems.AsNoTracking().SingleAsync(x=>x.BatchId==id && x.TargetOrganizationId==f.Target,ct));}
    private static async Task<(ArtimationRunBatch Batch,ArtimationRunBatchItem Item)> CreateBatchAsync(Fixture f,BatchSubject subject,CancellationToken ct,string? key=null)
    {var state=await BatchService(f,subject).CreateAsync(f.ActorOrganizationId,new(key??"batch."+Guid.NewGuid().ToString("N"),new[]{BatchSelection(f)}),subject.Owner,ct);return await ReadBatchAsync(f,state.Id,ct);}
    private static ArtimationRunAdmissionService BatchAdmission(Fixture f,BatchSubject subject,IArtimationPublishedRecipeAdmissionResolver? publications=null)=>
        OccurrenceService(f,subject.Clock,publications);
    private sealed class BatchCommitFault(bool afterCommit):DbTransactionInterceptor
    {
        internal bool Armed{get;set;}internal int Calls{get;private set;}
        private bool Select(DbContext? db){if(!Armed || db is not TenantDbContext tenant || !tenant.ChangeTracker.Entries<ArtimationRunBatchIntent>().Any())return false;Armed=false;Calls++;return true;}
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,TransactionEventData data,InterceptionResult result,CancellationToken ct=default)
        {if(!afterCommit && Select(data.Context))throw new InvalidOperationException("Synthetic batch commit initiation fault.");return ValueTask.FromResult(result);}
        public override Task TransactionCommittedAsync(DbTransaction transaction,TransactionEndEventData data,CancellationToken ct=default)
        {if(afterCommit && Select(data.Context))throw new InvalidOperationException("Synthetic batch committed response loss.");return Task.CompletedTask;}
    }
    private sealed class BatchTwoTenants(Fixture a,Fixture b):IArtimationConnectionRuntimeTenantScopeFactory
    {
        internal List<Guid> Requested{get;}=[];
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid target,CancellationToken ct=default)
        {ct.ThrowIfCancellationRequested();Requested.Add(target);var db=target==a.Target?a.OpenTenant():target==b.Target?b.OpenTenant():throw new InvalidOperationException("Unexpected canonical Target.");return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db,db));}
    }
    private static async Task RunBatchTwoTargetsAsync(Func<Fixture,Fixture,BatchSubject,BatchTwoTenants,CancellationToken,Task> test)
    {
        if(!Required)return;using var setup=new CancellationTokenSource(TimeSpan.FromMinutes(4));
        await using var a=await Fixture.CreateAsync(setup.Token);await using var b=await Fixture.CreateAsync(setup.Token);
        var actor=await a.CreateActorSubjectAsync(false,setup.Token);var subject=await SeedBatchAsync(a,actor,setup.Token);
        await using(var from=b.OpenActorControl())await using(var into=a.OpenActorControl())
        {
            into.AddRange(await from.Organizations.AsNoTracking().ToArrayAsync(setup.Token));
            into.AddRange(await from.OrganizationIdentityProviders.AsNoTracking().ToArrayAsync(setup.Token));
            into.AddRange(await from.ApplicationUserSyncSources.AsNoTracking().ToArrayAsync(setup.Token));
            into.AddRange(await from.ApplicationUserSyncSourceVersions.AsNoTracking().ToArrayAsync(setup.Token));
            var relation=new OrganizationRelationship{SourceOrganizationId=a.ActorOrganizationId,TargetOrganizationId=b.Target,
                RelationshipType=OrganizationRelationshipType.ProviderClient,EffectiveFromUtc=subject.Clock.Now.AddDays(-1),ExpiresAtUtc=subject.Clock.Now.AddDays(1)};
            into.Add(relation);into.Add(new ThirdPartyAccessGrant{UserId=a.UserId.ToString("D"),ActorOrganizationId=a.ActorOrganizationId,TargetOrganizationId=b.Target,
                RoleId=actor.RoleId,OrganizationRelationshipId=relation.Id,AccessPath=AccessPath.ProviderDelegated,Designation=AccessDesignation.Consultant,
                EffectiveFromUtc=subject.Clock.Now.AddDays(-1),ExpiresAtUtc=subject.Clock.Now.AddDays(1)});await into.SaveChangesAsync(setup.Token);
        }
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(120));await test(a,b,subject,new(a,b),deadline.Token);
    }
}
