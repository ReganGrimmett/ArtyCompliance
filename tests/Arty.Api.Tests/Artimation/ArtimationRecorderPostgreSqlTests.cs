using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRecorderPostgreSqlTests
{
    private static bool Required => Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION") == "1";

    [Fact]
    public async Task PostgreSql_restart_and_expired_session_replacement_preserve_canonical_state()
    {
        if (!Required) return;
        await using var database = await Database.CreateAsync();
        await using var fixture = await database.FixtureAsync();
        fixture.Clock.Now = fixture.Clock.Now.AddTicks(7); // PostgreSQL retains microseconds.
        var original = await fixture.Service.StartAsync(fixture.Command);
        var action = ArtimationRecorderTenantServiceTests.Action(1);
        var current = await fixture.Service.AppendAsync(original.SessionId, original.ConcurrencyToken, action, fixture.Actor);
        await using var restart = fixture.Open();
        var service = new ArtimationRecorderTenantService(restart, fixture.Clock);
        var recovered = await service.GetAsync(original.SessionId, fixture.Actor);
        Assert.Equal(current.Snapshot.Entries[0], recovered.Snapshot.Entries[0]);
        Assert.Equal(current.Context.CreatedAtUtc, recovered.Context.CreatedAtUtc);
        var retry = await service.AppendAsync(original.SessionId, original.ConcurrencyToken, action, fixture.Actor);
        Assert.Equal(recovered.ConcurrencyToken, retry.ConcurrencyToken);
        fixture.Clock.Now = original.Context.ExpiresAtUtc;
        var replacement = await service.StartAsync(fixture.Command with { RequestId = Guid.NewGuid() });
        Assert.Equal("Cancelled", (await service.GetAsync(original.SessionId, fixture.Actor)).State);
        Assert.Equal("Recording", replacement.State);
        current = await service.AppendAsync(replacement.SessionId, replacement.ConcurrencyToken,
            ArtimationRecorderTenantServiceTests.Action(1), fixture.Actor);
        var completed = await service.CompleteAsync(current.SessionId, current.ConcurrencyToken, fixture.Actor);
        fixture.Clock.Now = fixture.Clock.Now.AddHours(1);
        await using var finalRestart = fixture.Open();
        var historical = await new ArtimationRecorderTenantService(finalRestart, fixture.Clock).GetAsync(completed.SessionId, fixture.Actor);
        Assert.Equal("Completed", historical.State);
        Assert.Equal(completed.CompiledRecipeJson, historical.CompiledRecipeJson);
        Assert.Equal(6, await finalRestart.ArtimationAuditEvents.CountAsync());
    }

    [Theory]
    [InlineData("recording")]
    [InlineData("recipe")]
    [InlineData("connection")]
    public async Task PostgreSql_concurrent_authority_change_rolls_back_event_and_audit(string mutation)
    {
        if (!Required) return;
        await using var database = await Database.CreateAsync();
        await using var fixture = await database.FixtureAsync();
        var original = await fixture.Service.StartAsync(fixture.Command);
        await using var stale = fixture.Open();
        await stale.ArtimationRecordingSessions.SingleAsync();
        await stale.ArtimationDefinitions.SingleAsync();
        await stale.ArtimationConnectionVersions.Include(value => value.Connection).SingleAsync();
        if (mutation == "recording")
            await fixture.Service.AppendAsync(original.SessionId, original.ConcurrencyToken,
                ArtimationRecorderTenantServiceTests.Action(1), fixture.Actor);
        else
        {
            await using var author = fixture.Open();
            if (mutation == "recipe")
            {
                var recipe = await author.ArtimationDefinitions.SingleAsync();
                recipe.ConcurrencyToken = Guid.NewGuid();
                recipe.Status = ArtimationLifecycleStatuses.Retired;
            }
            else
            {
                var connection = await author.ArtimationConnections.SingleAsync();
                connection.ConcurrencyToken = Guid.NewGuid();
                connection.Status = ArtimationConnectionStatuses.Retired;
            }
            await author.SaveChangesAsync();
        }
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() =>
            new ArtimationRecorderTenantService(stale, fixture.Clock).AppendAsync(original.SessionId,
                original.ConcurrencyToken, ArtimationRecorderTenantServiceTests.Action(1), fixture.Actor));
        await using var verify = fixture.Open();
        var row = await verify.ArtimationRecordingSessions.SingleAsync();
        var result = await new ArtimationRecorderTenantService(verify, fixture.Clock).GetAsync(row.Id, fixture.Actor);
        Assert.Equal(mutation == "recording" ? 1 : 0, result.ActionCount);
        Assert.Equal(mutation == "recording" ? 2 : 1, await verify.ArtimationAuditEvents.CountAsync());
    }

    [Fact]
    public async Task PostgreSql_migration_constraints_and_local_down_up_are_valid()
    {
        if (!Required) return;
        await using var database = await Database.CreateAsync();
        await using var fixture = await database.FixtureAsync();
        var original = await fixture.Service.StartAsync(fixture.Command);
        var invalidState = await Assert.ThrowsAsync<PostgresException>(() =>
            fixture.Db.Database.ExecuteSqlRawAsync("""UPDATE artimation_recording_sessions SET "State" = 'Invalid'"""));
        Assert.Equal(PostgresErrorCodes.CheckViolation, invalidState.SqlState);
        var invalidDeadline = await Assert.ThrowsAsync<PostgresException>(() =>
            fixture.Db.Database.ExecuteSqlRawAsync("""UPDATE artimation_recording_sessions SET "ExpiresAtUtc" = "CreatedAtUtc" + interval '16 minutes'"""));
        Assert.Equal(PostgresErrorCodes.CheckViolation, invalidDeadline.SqlState);
        var invalidCompleted = await Assert.ThrowsAsync<PostgresException>(() =>
            fixture.Db.Database.ExecuteSqlRawAsync("""UPDATE artimation_recording_sessions SET "State" = 'Completed'"""));
        Assert.Equal(PostgresErrorCodes.CheckViolation, invalidCompleted.SqlState);
        var invalidDelete = await Assert.ThrowsAsync<PostgresException>(() =>
            fixture.Db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM artimation_connections WHERE "Id" = {fixture.Connection.Id}"""));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, invalidDelete.SqlState);
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() =>
            fixture.Db.Database.ExecuteSqlRawAsync("""
                INSERT INTO artimation_recording_sessions
                  ("Id","OwnerOrganizationId","ActorUserId","RecipeDefinitionId","ConnectionId","ConnectionVersionId",
                   "DraftConcurrencyToken","ContextJson","ContextFingerprint","SnapshotJson","SnapshotFingerprint",
                   "State","ConcurrencyToken","CompiledRecipeJson","CreatedAtUtc","UpdatedAtUtc","ExpiresAtUtc")
                SELECT gen_random_uuid(),"OwnerOrganizationId","ActorUserId","RecipeDefinitionId","ConnectionId","ConnectionVersionId",
                   "DraftConcurrencyToken","ContextJson","ContextFingerprint","SnapshotJson","SnapshotFingerprint",
                   "State","ConcurrencyToken","CompiledRecipeJson","CreatedAtUtc","UpdatedAtUtc","ExpiresAtUtc"
                FROM artimation_recording_sessions
                """));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);
        Assert.Equal("Recording", (await fixture.Service.GetAsync(original.SessionId, fixture.Actor)).State);
        var migrations = fixture.Db.Database.GetMigrations().ToArray();
        var recorderIndex = Array.FindIndex(migrations, value => value.EndsWith("_Step241FDurableRecorder", StringComparison.Ordinal));
        Assert.True(recorderIndex > 0);
        await fixture.Db.GetService<IMigrator>().MigrateAsync(migrations[recorderIndex - 1]);
        await fixture.Db.GetService<IMigrator>().MigrateAsync(migrations[^1]);
        fixture.Db.ChangeTracker.Clear();
        Assert.Empty(await fixture.Db.ArtimationRecordingSessions.ToArrayAsync());
        Assert.Single(await fixture.Db.ArtimationDefinitions.ToArrayAsync());
        Assert.Single(await fixture.Db.ArtimationConnectionVersions.ToArrayAsync());
        Assert.False(fixture.Db.Database.HasPendingModelChanges());
    }

    internal sealed class Database : IAsyncDisposable
    {
        private readonly string _admin;
        private readonly string _name;
        private readonly string _tenant;
        private Database(string admin, string name, string tenant) => (_admin, _name, _tenant) = (admin, name, tenant);
        public static async Task<Database> CreateAsync()
        {
            var source = Environment.GetEnvironmentVariable("ARTY_STEP240EB2C3_POSTGRES");
            Assert.False(string.IsNullOrWhiteSpace(source), "Configured local PostgreSQL acceptance connection is required.");
            var name = "arty_step241f_recorder_" + Guid.NewGuid().ToString("N");
            var admin = new NpgsqlConnectionStringBuilder(source) { Database = "postgres", Pooling = false }.ConnectionString;
            var tenant = new NpgsqlConnectionStringBuilder(source) { Database = name }.ConnectionString;
            await using var connection = new NpgsqlConnection(admin);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"""CREATE DATABASE "{name}" """;
            await command.ExecuteNonQueryAsync();
            var database = new Database(admin, name, tenant);
            try
            {
                await using var db = new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(tenant).Options);
                await db.Database.MigrateAsync();
                return database;
            }
            catch { await database.DisposeAsync(); throw; }
        }
        public DbContextOptions<TenantDbContext> Options =>
            new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(_tenant).Options;
        public Task<ArtimationRecorderTenantServiceTests.Fixture> FixtureAsync() =>
            ArtimationRecorderTenantServiceTests.Fixture.CreateAsync(options:
                new DbContextOptionsBuilder<TenantDbContext>().UseNpgsql(_tenant).Options);
        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();
            await using var connection = new NpgsqlConnection(_admin);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"""DROP DATABASE IF EXISTS "{_name}" WITH (FORCE)""";
            await command.ExecuteNonQueryAsync();
        }
    }
}