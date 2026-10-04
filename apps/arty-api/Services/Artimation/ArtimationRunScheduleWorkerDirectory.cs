using System.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

internal interface IArtimationRunScheduleWorkerDirectory
{
    Task<ArtimationRunScheduleDirectoryPage?> ClaimPageAsync(ArtimationRunScheduleWorkerOptions options,CancellationToken cancellationToken);
}
internal sealed class ArtimationRunScheduleDirectoryPage : IAsyncDisposable
{
    private readonly Func<Guid,string?,CancellationToken,Task> _advance;
    private readonly Func<Task> _release;
    private int _next;
    private bool _disposed;
    internal IReadOnlyList<Guid> Targets { get; }
    internal ArtimationRunScheduleDirectoryPage(IReadOnlyList<Guid> targets,Func<Guid,string?,CancellationToken,Task> advance,Func<Task> release)
    { Targets=targets; _advance=advance; _release=release; }
    internal async Task AdvanceAsync(Guid target,string? code,CancellationToken token)
    {
        if(_disposed||_next>=Targets.Count||Targets[_next]!=target)throw Changed();
        await _advance(target,code,token); _next++;
    }
    internal Task RecordFailureAsync(Guid target,string code,CancellationToken token)
    {
        if(_disposed||_next==0||Targets[_next-1]!=target)throw Changed();
        return _advance(target,code,token);
    }
    public async ValueTask DisposeAsync(){if(_disposed)return;_disposed=true;await _release();}
    private static ArtimationRunScheduleWorkerException Changed()=>new(409,"artimation.schedule.worker.directory_changed");
}

/// <summary>Existing canonical authority IDs only. No directory transaction survives the returned bookkeeping claim.</summary>
internal sealed class ArtimationRunScheduleWorkerDirectory(IArtimationConnectionControlPlaneScopeFactory controls,TimeProvider clock)
    : IArtimationRunScheduleWorkerDirectory
{
    public async Task<ArtimationRunScheduleDirectoryPage?> ClaimPageAsync(ArtimationRunScheduleWorkerOptions options,CancellationToken token)
    {
        options.RequireValid(); var now=Now(); var claim=Guid.NewGuid();
        await using var scope=await controls.OpenAsync(token); var db=scope.Db;
        RequireClean(db);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO artimation_run_schedule_worker_checkpoint (\"PartitionKey\",\"UpdatedAtUtc\",\"ConcurrencyToken\") VALUES ({"default"},{now},{Guid.NewGuid()}) ON CONFLICT (\"PartitionKey\") DO NOTHING",token);
        var row=await db.Set<ArtimationRunScheduleWorkerCheckpoint>().FromSqlInterpolated(
            $"SELECT * FROM artimation_run_schedule_worker_checkpoint WHERE \"PartitionKey\" = {"default"} FOR UPDATE").SingleAsync(token);
        if(row.ClaimExpiresAtUtc>now)return null;
        var targets=await ReadAfterAsync(db,row.LastTargetOrganizationId,options.TargetsPerSweep,token);
        row.ClaimId=claim; row.ClaimExpiresAtUtc=now.AddSeconds(options.DirectoryClaimSeconds); row.UpdatedAtUtc=now; row.ConcurrencyToken=Guid.NewGuid();
        await db.SaveChangesAsync(token); await transaction.CommitAsync(token);
        return new(targets,(target,code,ct)=>AdvanceAsync(claim,target,code,ct),()=>ReleaseAsync(claim));
    }
    private static async Task<IReadOnlyList<Guid>> ReadAfterAsync(Arty.Api.Data.ArtyDbContext db,Guid? cursor,int take,CancellationToken token)
    {
        var after=cursor??Guid.Empty;
        // Fixed model table/column names; UUID cursor and cap are parameters, never string/culture comparisons.
        var suffix=await db.Database.SqlQuery<Guid>($"""
            SELECT a."OrganizationId" AS "Value"
            FROM organization_authority_states a
            JOIN organizations o ON o."Id" = a."OrganizationId"
            JOIN organization_data_instances i ON i."Id" = a."CurrentInstanceId" AND i."OrganizationId" = a."OrganizationId"
            WHERE o."IsActive" AND a."Status" = 'Stable' AND i."LifecycleState" = 'Ready' AND i."Purpose" = 'Working'
              AND a."OrganizationId" > {after}
            ORDER BY a."OrganizationId" LIMIT {take}
            """).ToArrayAsync(token);
        if(suffix.Length==take||!cursor.HasValue)return suffix;
        var remaining=take-suffix.Length;
        var prefix=await db.Database.SqlQuery<Guid>($"""
            SELECT a."OrganizationId" AS "Value"
            FROM organization_authority_states a
            JOIN organizations o ON o."Id" = a."OrganizationId"
            JOIN organization_data_instances i ON i."Id" = a."CurrentInstanceId" AND i."OrganizationId" = a."OrganizationId"
            WHERE o."IsActive" AND a."Status" = 'Stable' AND i."LifecycleState" = 'Ready' AND i."Purpose" = 'Working'
              AND a."OrganizationId" <= {after}
            ORDER BY a."OrganizationId" LIMIT {remaining}
            """).ToArrayAsync(token);
        return suffix.Concat(prefix).Distinct().Take(take).ToArray();
    }
    private async Task AdvanceAsync(Guid claim,Guid target,string? code,CancellationToken token)
    {
        if(code is not(null or "TenantUnavailable" or "WorkerUnavailable"))throw new ArtimationRunScheduleWorkerException(400,"artimation.schedule.worker.code_invalid");
        await using var scope=await controls.OpenAsync(token); var db=scope.Db; RequireClean(db);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token);
        var row=await db.Set<ArtimationRunScheduleWorkerCheckpoint>().FromSqlInterpolated(
            $"SELECT * FROM artimation_run_schedule_worker_checkpoint WHERE \"PartitionKey\" = {"default"} FOR UPDATE").SingleAsync(token);
        var now=Now();
        if(row.ClaimId!=claim||row.ClaimExpiresAtUtc<=now)throw new ArtimationRunScheduleWorkerException(409,"artimation.schedule.worker.directory_changed");
        row.LastTargetOrganizationId=target; row.UpdatedAtUtc=now; row.ConcurrencyToken=Guid.NewGuid();
        if(code is not null){row.LastFailureTargetOrganizationId=target;row.LastFailureCode=code;}
        await db.SaveChangesAsync(token); await transaction.CommitAsync(token);
    }
    private async Task ReleaseAsync(Guid claim)
    {
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(15)); var token=deadline.Token;
        await using var scope=await controls.OpenAsync(token); var db=scope.Db; RequireClean(db);
        await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted,token);
        var row=await db.Set<ArtimationRunScheduleWorkerCheckpoint>().FromSqlInterpolated(
            $"SELECT * FROM artimation_run_schedule_worker_checkpoint WHERE \"PartitionKey\" = {"default"} FOR UPDATE").SingleAsync(token);
        if(row.ClaimId!=claim)return;
        row.ClaimId=null;row.ClaimExpiresAtUtc=null;row.UpdatedAtUtc=Now();row.ConcurrencyToken=Guid.NewGuid();
        await db.SaveChangesAsync(token);await transaction.CommitAsync(token);
    }
    private DateTime Now()=>ArtimationRunScheduleWorkerRules.Utc(clock.GetUtcNow().UtcDateTime);
    private static void RequireClean(Arty.Api.Data.ArtyDbContext db)
    {
        if(db.ChangeTracker.HasChanges()||db.Database.CurrentTransaction is not null||System.Transactions.Transaction.Current is not null)
            throw new ArtimationRunScheduleWorkerException(409,"artimation.schedule.worker.caller_scope");
        if(!db.Database.IsNpgsql())throw new ArtimationRunScheduleWorkerException(503,"artimation.schedule.worker.provider_unavailable");
    }
}