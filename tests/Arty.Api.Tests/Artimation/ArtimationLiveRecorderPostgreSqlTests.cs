using Arty.Api.Data.Tenant.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Row=Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationLiveRecorderPostgreSqlTests
{
    private static bool Required=>Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION")=="1";
    [Fact]
    public async Task PostgreSql_cancellation_between_session_and_definition_reads_rolls_back_stale_queue_and_private_values()
    {
        if(!Required)return;
        await using var database=await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();await using var f=await database.FixtureAsync();
        var original=await f.Service.StartAsync(f.Command);original=await f.Service.EnableLiveAsync(original.SessionId,original.ConcurrencyToken,f.Actor,default);
        await using var stale=f.Open();await stale.ArtimationRecordingSessions.SingleAsync();
        await f.Service.CancelAsync(original.SessionId,original.ConcurrencyToken,f.Actor);
        var service=new ArtimationRecorderTenantService(stale,f.Clock);
        await Assert.ThrowsAnyAsync<Exception>(()=>service.QueueLiveAsync(original.SessionId,new(original.ConcurrencyToken,ArtimationRecorderTenantServiceTests.Action(1)),f.Actor,new ArtimationLiveRecorderTenantTests.Protector(),default));
        await using var verify=f.Open();Assert.Empty(await verify.Set<Row>().ToArrayAsync());Assert.Equal("Cancelled",(await new ArtimationRecorderTenantService(verify,f.Clock).GetAsync(original.SessionId,f.Actor)).State);
    }
    [Fact]
    public async Task PostgreSql_live_recording_queue_restarts_without_fabricated_action_and_pending_commands_cannot_be_reassigned()
    {
        if(!Required)return;
        await using var database=await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();await using var f=await database.FixtureAsync();
        var original=await f.Service.StartAsync(f.Command);original=await f.Service.EnableLiveAsync(original.SessionId,original.ConcurrencyToken,f.Actor,default);
        var body=new Arty.Application.Artimation.Recording.ArtimationLiveRecordingQueueRequest(original.ConcurrencyToken,ArtimationRecorderTenantServiceTests.Action(1));
        var queued=await f.Service.QueueLiveAsync(original.SessionId,body,f.Actor,new ArtimationLiveRecorderTenantTests.Protector(),default);
        await using var restarted=f.Open();var service=new ArtimationRecorderTenantService(restarted,f.Clock);
        Assert.Equal(queued,await service.QueueLiveAsync(original.SessionId,body,f.Actor,new ArtimationLiveRecorderTenantTests.Protector(),default));
        Assert.Empty((await service.GetAsync(original.SessionId,f.Actor)).Snapshot.Entries);Assert.Single(await restarted.Set<Row>().ToArrayAsync());
        await Assert.ThrowsAnyAsync<Exception>(()=>service.QueueLiveAsync(original.SessionId,body with{Action=body.Action with{ClientEventId=Guid.NewGuid()}},f.Actor,new ArtimationLiveRecorderTenantTests.Protector(),default));
        Assert.False(restarted.Database.HasPendingModelChanges());
    }
    [Fact]
    public async Task PostgreSql_live_recording_migration_is_reversible_when_empty_and_rejects_destroying_live_history()
    {
        if(!Required)return;
        await using var database=await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();await using var f=await database.FixtureAsync();
        var migrations=f.Db.Database.GetMigrations().ToArray();var index=Array.FindIndex(migrations,x=>x.EndsWith("_Step241KLiveRecorder",StringComparison.Ordinal));Assert.True(index>0);
        await f.Db.GetService<IMigrator>().MigrateAsync(migrations[index-1]);await f.Db.GetService<IMigrator>().MigrateAsync(migrations[^1]);
        var original=await f.Service.StartAsync(f.Command);original=await f.Service.EnableLiveAsync(original.SessionId,original.ConcurrencyToken,f.Actor,default);
        await f.Service.QueueLiveAsync(original.SessionId,new(original.ConcurrencyToken,ArtimationRecorderTenantServiceTests.Action(1)),f.Actor,new ArtimationLiveRecorderTenantTests.Protector(),default);
        var error=await Assert.ThrowsAsync<PostgresException>(()=>f.Db.GetService<IMigrator>().MigrateAsync(migrations[index-1]));Assert.Equal("P0001",error.SqlState);
        f.Db.ChangeTracker.Clear();Assert.Single(await f.Db.Set<Row>().ToArrayAsync());Assert.True((await f.Service.GetAsync(original.SessionId,f.Actor)).LiveRequested);
        Assert.False(f.Db.Database.HasPendingModelChanges());
    }
}