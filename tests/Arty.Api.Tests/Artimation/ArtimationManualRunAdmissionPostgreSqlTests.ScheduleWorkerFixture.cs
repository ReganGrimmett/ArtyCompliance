using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private static ArtimationRunScheduleWorkerOptions WorkerOptions()=>new(){TargetsPerSweep=1,DecisionsPerSweep=10};
    private static ArtimationRunScheduleSweepService WorkerSweep(Fixture f,OccurrenceClock clock,IArtimationScheduledOccurrenceExecutor? executor=null,
        IArtimationRunScheduleWorkerDirectory? directory=null,IArtimationConnectionRuntimeTenantScopeFactory? tenants=null,ArtimationRunScheduleWorkerOptions? options=null)
    {
        var bounded=options??WorkerOptions();return new(directory??new ArtimationRunScheduleWorkerDirectory(f.ControlPlanes,clock),tenants??f.RuntimeTenants,
            new(clock,bounded),executor??new ArtimationScheduledOccurrenceExecutor(OccurrenceService(f,clock)),bounded,clock);
    }
    private static async Task<ArtimationRunScheduleWorkerCandidate> ClaimWorkerAsync(Fixture f,OccurrenceClock clock,CancellationToken ct)
    {await using var db=f.OpenTenant();return Assert.Single(await new ArtimationRunScheduleDispatchService(clock,WorkerOptions()).ClaimDueAsync(db,f.Target,1,ct));}
    private static async Task EnsureWorkerDirectorySchemaAsync(Fixture f,OccurrenceClock clock,CancellationToken ct)
    {
        await using var db=f.OpenActorControl();var model=db.GetService<IDesignTimeModel>().Model;
        var types=new[]{typeof(OrganizationDataInstance),typeof(OrganizationAuthorityState),typeof(ArtimationRunScheduleWorkerCheckpoint)};
        var principals=types.Append(typeof(Organization)).ToArray();
        foreach(var type in types)
        {
            var entity=model.FindEntityType(type)!;var store=StoreObjectIdentifier.Table(entity.GetTableName()!,entity.GetSchema());
            var columns=entity.GetProperties().Select(property=>WorkerQuote(property.GetColumnName(store)!)+" "+
                (property.GetColumnType()??property.GetRelationalTypeMapping().StoreType)+(property.IsNullable?string.Empty:" NOT NULL")).ToList();
            columns.Add("PRIMARY KEY ("+string.Join(",",entity.FindPrimaryKey()!.Properties.Select(value=>WorkerQuote(value.GetColumnName(store)!)))+")");
            foreach(var key in entity.GetKeys().Where(value=>value!=entity.FindPrimaryKey()))columns.Add("UNIQUE ("+string.Join(",",key.Properties.Select(value=>WorkerQuote(value.GetColumnName(store)!)))+")");
            foreach(var index in entity.GetIndexes().Where(value=>value.IsUnique))columns.Add("UNIQUE ("+string.Join(",",index.Properties.Select(value=>WorkerQuote(value.GetColumnName(store)!)))+")");
            foreach(var check in entity.GetCheckConstraints())columns.Add("CONSTRAINT "+WorkerQuote(check.Name)+" CHECK ("+check.Sql+")");
            foreach(var foreign in entity.GetForeignKeys().Where(value=>principals.Contains(value.PrincipalEntityType.ClrType)))
            {
                var principal=StoreObjectIdentifier.Table(foreign.PrincipalEntityType.GetTableName()!,foreign.PrincipalEntityType.GetSchema());
                columns.Add("FOREIGN KEY ("+string.Join(",",foreign.Properties.Select(value=>WorkerQuote(value.GetColumnName(store)!)))+") REFERENCES "+WorkerQuote(principal.Name)+
                    " ("+string.Join(",",foreign.PrincipalKey.Properties.Select(value=>WorkerQuote(value.GetColumnName(principal)!)))+") ON DELETE RESTRICT");
            }
            var sql="CREATE TABLE "+WorkerQuote(store.Name)+" ("+string.Join(",",columns)+")";await db.Database.ExecuteSqlRawAsync(sql,ct);
        }
        var instance=new OrganizationDataInstance{OrganizationId=f.Target,RegistrationIdempotencyKey=Guid.NewGuid(),HostingModel="PlatformHosted",Purpose="Working",LifecycleState="Ready",
            ServerHost="synthetic.invalid",DatabaseName="canonical-test-only",StorageBindingKey="synthetic-target",RegisteredAccessPath="DirectMember",CreatedAtUtc=clock.Now};
        db.Add(instance);await db.SaveChangesAsync(ct);
        db.Add(new OrganizationAuthorityState{OrganizationId=f.Target,CurrentInstanceId=instance.Id,Status="Stable",EstablishedAtUtc=clock.Now,UpdatedAtUtc=clock.Now});await db.SaveChangesAsync(ct);
    }
    private static string WorkerQuote(string value)=>"\""+value.Replace("\"","\"\"")+"\"";
    private static async Task<(string Migration,string Previous,string Latest)> WorkerMigrationAsync(TenantDbContext db,CancellationToken ct)
    {
        Assert.False(db.Database.HasPendingModelChanges());var assembly=db.GetService<IMigrationsAssembly>();var ordered=db.Database.GetMigrations().ToArray();
        var migration=Assert.Single(assembly.Migrations,pair=>assembly.CreateMigration(pair.Value,db.Database.ProviderName!).UpOperations.OfType<CreateTableOperation>().Any(value=>value.Name=="artimation_run_schedule_dispatch_state"));
        Assert.EndsWith("_Step241GRunScheduleWorker",migration.Key);
        Assert.Equal(3,assembly.CreateMigration(migration.Value,db.Database.ProviderName!).UpOperations.OfType<CreateTableOperation>().Count());
        Assert.Contains(migration.Key,await db.Database.GetAppliedMigrationsAsync(ct));var index=Array.IndexOf(ordered,migration.Key);Assert.True(index>0);return(migration.Key,ordered[index-1],ordered[^1]);
    }
    private sealed class WorkerExecutor(ArtimationRunAdmissionService production):IArtimationScheduledOccurrenceExecutor
    {
        public int Calls{get;private set;}public Func<Task>? AfterCommit{get;init;}
        public async Task<ArtimationScheduledRunAdmissionResult> AdmitAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken ct)
        {Assert.Null(db.Database.CurrentTransaction);Assert.False(db.ChangeTracker.HasChanges());Calls++;var result=await production.AdmitScheduledAsync(db,target,candidate.Command,ct);if(AfterCommit is not null)await AfterCommit();return result;}
        public Task<ArtimationScheduledOccurrenceAcknowledgment?> AcknowledgeAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken ct)=>production.ReadCommittedScheduledOccurrenceAsync(db,target,candidate,ct);
    }
    private sealed class WorkerAdmissionGate(ArtimationRunAdmissionService production):IArtimationScheduledOccurrenceExecutor
    {
        private readonly TaskCompletionSource<bool> _entered=new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered=>_entered.Task;public void Release()=>_release.TrySetResult(true);
        public async Task<ArtimationScheduledRunAdmissionResult> AdmitAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken ct)
        {Assert.Null(db.Database.CurrentTransaction);_entered.TrySetResult(true);await _release.Task.WaitAsync(ct);return await production.AdmitScheduledAsync(db,target,candidate.Command,ct);}
        public Task<ArtimationScheduledOccurrenceAcknowledgment?> AcknowledgeAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken ct)=>production.ReadCommittedScheduledOccurrenceAsync(db,target,candidate,ct);
    }
}