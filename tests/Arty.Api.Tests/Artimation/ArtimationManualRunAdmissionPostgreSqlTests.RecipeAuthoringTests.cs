using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_recipe_authoring_test_snapshot_recovery_constraints_and_guarded_migration()=>RunAsync(async(f,ct)=>
    {
        await using(var empty=f.OpenTenant()) {
            var assembly=empty.GetService<IMigrationsAssembly>();var migrations=empty.Database.GetMigrations().ToArray();
            var id=Assert.Single(migrations,x=>x.EndsWith("_Step241KGovernedRecipeAuthoringTests"));var index=Array.IndexOf(migrations,id);
            var migration=assembly.CreateMigration(assembly.Migrations[id],empty.Database.ProviderName!);
            Assert.Equal(new[]{"artimation_recipe_test_invocations","artimation_recipe_test_runs","artimation_recipe_test_snapshots"},migration.UpOperations.OfType<CreateTableOperation>().Select(x=>x.Name).Order());
            Assert.Empty(migration.UpOperations.OfType<AlterColumnOperation>());Assert.Empty(migration.UpOperations.OfType<AddColumnOperation>());Assert.IsType<SqlOperation>(migration.DownOperations[0]);
            await empty.GetService<IMigrator>().MigrateAsync(migrations[index-1],ct);await empty.GetService<IMigrator>().MigrateAsync(migrations[^1],ct);
            Assert.False(empty.Database.HasPendingModelChanges());
        }
        var actor=new ArtimationActorContext(f.UserId,f.Target,f.Target,"DirectMember",null,null);
        var current=ArtimationRecipeTestRunTests.Context(f.UserId,f.Target);Guid recipe;Guid run;Guid snapshot;Guid token;QueueArtimationRecipeTestRequest request;
        await using(var db=f.OpenTenant()) {
            var recipes=new ArtimationRecipeTenantService(db);var created=await recipes.CreateAsync(new("recipe.test.pg","Organization",f.Target,f.Target,actor),ct);recipe=created.Id;
            var saved=await recipes.SaveAuthoringCheckpointAsync(f.Target,recipe,created.ConcurrencyToken,ArtimationRecipeTestRunTests.Draft(),actor,ct);
            var draft=ArtimationGovernanceRules.NormalizeConnectionDraft("portal",new("Commercial",ArtimationAuthenticationModes.None,null,["portal.example.test"],[],[],[],"{}"));
            var connection=new ArtimationConnection{TargetOrganizationId=f.Target,Key="recipe.test.pg",ServiceType="portal",Status="Active",CurrentPublishedVersionNumber=1};
            var version=new ArtimationConnectionVersion{Connection=connection,ArtimationConnectionId=connection.Id,VersionNumber=1,CloudEnvironment=draft.CloudEnvironment,AuthenticationMode=draft.AuthenticationMode,ApprovedHostsJson=JsonSerializer.Serialize(draft.ApprovedHosts),MetadataJson=draft.MetadataJson,Fingerprint=ArtimationFingerprint.ComputeConnection("portal",draft)};
            db.AddRange(connection,version);await db.SaveChangesAsync(ct);
            request=new(Guid.NewGuid(),saved.ConcurrencyToken,"Step","a",connection.Id,version.Id,"{}",120);
            async Task<ArtimationRecipeTestRunState> Admit() {
                await using var concurrent=f.OpenTenant();
                return await new ArtimationRecipeTestRunTenantService(concurrent,f.Authority).QueueAsync(f.Target,recipe,request,current,ct);
            }
            var admitted=await Task.WhenAll(Admit(),Admit());Assert.Equal(admitted[0],admitted[1]);var state=admitted[0];
            run=state.Id;snapshot=state.SnapshotId;token=state.ConcurrencyToken;Assert.Equal("Queued",state.State);
        }
        await using(var restart=f.OpenTenant()) {
            var service=new ArtimationRecipeTestRunTenantService(restart,f.Authority);var state=await service.GetAsync(f.Target,recipe,run,current,ct);
            Assert.Equal(snapshot,state.SnapshotId);Assert.Equal(state,await service.QueueAsync(f.Target,recipe,request,current,ct));
            Assert.Single(await restart.Set<ArtimationRecipeTestRun>().ToArrayAsync(ct));Assert.False(await restart.ArtimationVersions.AnyAsync(x=>x.ArtimationDefinitionId==recipe,ct));
            var foreign=Guid.NewGuid();await Assert.ThrowsAsync<PostgresException>(()=>restart.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_recipe_test_runs SET \"RequestedActorOrganizationId\"={foreign} WHERE \"Id\"={run}",ct));
            var migrations=restart.Database.GetMigrations().ToArray();var index=Array.FindIndex(migrations,x=>x.EndsWith("_Step241KGovernedRecipeAuthoringTests"));
            var blocked=await Assert.ThrowsAsync<PostgresException>(()=>restart.GetService<IMigrator>().MigrateAsync(migrations[index-1],ct));Assert.Equal(PostgresErrorCodes.RaiseException,blocked.SqlState);
            Assert.Equal(state,await service.GetAsync(f.Target,recipe,run,current,ct));Assert.False(restart.Database.HasPendingModelChanges());
            var cancelled=await service.CancelAsync(f.Target,recipe,run,token,current,ct);Assert.Equal("Cancelled",cancelled.State);
        }
        await using(var final=f.OpenTenant()) {
            Assert.Equal("Cancelled",(await final.Set<ArtimationRecipeTestRun>().SingleAsync(ct)).State);
            Assert.Single(await final.Set<ArtimationRecipeTestSnapshot>().ToArrayAsync(ct));
        }
    });
}