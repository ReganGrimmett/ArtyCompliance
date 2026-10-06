using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private static ArtimationRecipeTestRunnerService RecipeRunner(Fixture f,ArtyDbContext central,ArtimationRecipeTestOutputStorage? storage=null)
    {
        var registry=new ArtimationRunnerRegistryService(central);var identity=new ArtimationRunnerWorkloadIdentityResolver(central,registry);
        return new(identity,f.ControlPlanes,f.RuntimeTenants,new(identity,f.ControlPlanes,f.RuntimeTenants),f.Authority,
            new(f.ControlPlanes,TimeProvider.System),registry,new(central),f.OutputProtector,new LiveOutputSyntheticSecrets(),storage??new ArtimationRecipeTestOutputStorage(f.Target));
    }
    [Theory]
    [InlineData(false,false)][InlineData(true,false)][InlineData(true,true)]
    public Task PostgreSql_recipe_runner_claim_replay_scheduler_receipts_and_guarded_migration(bool script,bool capture)=>RunAsync(async(f,ct)=>
    {
        await using(var empty=f.OpenTenant()) {
            var migrations=empty.Database.GetMigrations().ToArray();var id=Assert.Single(migrations,x=>x.EndsWith("_Step241KAuthenticatedRecipeTestRunner"));var index=Array.IndexOf(migrations,id);
            var assembly=empty.GetService<IMigrationsAssembly>();var migration=assembly.CreateMigration(assembly.Migrations[id],empty.Database.ProviderName!);
            Assert.Equal("artimation_recipe_test_claims",Assert.Single(migration.UpOperations.OfType<CreateTableOperation>()).Name);
            var column=Assert.Single(migration.UpOperations.OfType<AddColumnOperation>());Assert.Equal("AdmissionToken",column.Name);Assert.True(column.IsNullable);
            Assert.Empty(migration.UpOperations.OfType<AlterColumnOperation>());Assert.IsType<SqlOperation>(migration.DownOperations[0]);
            await empty.GetService<IMigrator>().MigrateAsync(migrations[index-1],ct);await empty.GetService<IMigrator>().MigrateAsync(migrations[^1],ct);Assert.False(empty.Database.HasPendingModelChanges());
        }
        if(script)await f.PublishLiveOutputRecipeAsync(ct);
        await using var seed=await f.ControlPlanes.OpenAsync(ct);
        var enrolled=await SeedWorkloadConsumptionAsync(f,seed.Db,ct);await SeedRunnerOperationActorAsync(f,seed.Db,ct);
        var role=await seed.Db.OrganizationMemberships.AsNoTracking().SingleAsync(x=>x.UserId==f.UserId.ToString("D"),ct);
        var testPermission=new Permission{Name=P.Validation.Test,Module="Artimation",Description="Synthetic Recipe runner permission."};
        seed.Db.AddRange(testPermission,new RolePermission{RoleId=role.RoleId,PermissionId=testPermission.Id},
            new OrganizationMembership{UserId=f.UserId.ToString("D"),OrganizationId=f.Target,RoleId=role.RoleId});await seed.Db.SaveChangesAsync(ct);seed.Db.ChangeTracker.Clear();
        Guid runId;Guid recipe;
        await using(var db=f.OpenTenant()) {
            var actor=new ArtimationActorContext(f.UserId,f.Target,f.Target,"DirectMember",null,null);var recipes=new ArtimationRecipeTenantService(db,f.OutputProtector);
            var created=await recipes.CreateAsync(new("recipe.runner.pg","Organization",f.Target,f.Target,actor),ct);recipe=created.Id;
            var source=await f.Authority.RequireAsync(db,f.Target,f.RuntimeId,f.RuntimeVersionId,f.RuntimeFingerprint,ct);
            var graph=script?JsonSerializer.Serialize(new{graphVersion=2,entryNodeId="root",nodes=new[]{new{id="root",type="action",actionType="script.powershell",actionVersion=1,scriptOwnerOrganizationId=f.Target,scriptDefinitionId=f.LiveScript!.ScriptDefinitionId,scriptVersionId=f.LiveScript.ScriptVersionId,parameters=new{},timeoutSeconds=120}}}):"""{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""";
            var saved=await recipes.SaveAuthoringCheckpointAsync(f.Target,recipe,created.ConcurrencyToken,new("Recipe runner PG",null,2,"Windows","microsoft.graph",graph,["Commercial"],source.Descriptor.ApprovedHosts),actor,ct);
            if (!script) { await recipes.PublishAsync(new(recipe,saved.ConcurrencyToken,actor),ct); saved=(await recipes.GetWorkspaceAsync(f.Target,recipe,actor,ct)).Recipe.State; }
            var artifact = new Artifact { OwnerOrganizationId=f.Target, CollectionMethod="Automatic", Name="Recipe test admission" };
            db.AddRange(artifact,new OrganizationArtifactConfiguration { ArtifactId=artifact.Id,TargetOrganizationId=f.Target,IntegrationConnectionId=f.RuntimeId,
                AutomationConfigurationJson=JsonSerializer.Serialize(new { artifactAutomationUi=new { recipeId=recipe,wizardStep=2 } }) });
            await db.SaveChangesAsync(ct);
            var current=ArtimationRecipeTestRunTests.Context(f.UserId,f.Target) with { Permissions=f.Current.Permissions.Concat(new[]{P.Validation.Test,Arty.Application.Security.ArtyPermissions.Artifact.View}).ToHashSet() };
            var request=new QueueConfiguredArtifactTestRequest(Guid.NewGuid(),saved.ConcurrencyToken,TimeoutSeconds:120);
            var queue=new ArtimationRecipeTestRunTenantService(db,f.Authority,f.OutputProtector);
            var state=await queue.QueueConfiguredArtifactAsync(f.Target,artifact.Id,request,current,ct); runId=state.Id;
            var replay=await queue.QueueConfiguredArtifactAsync(f.Target,artifact.Id,request,current,ct);
            Assert.Equal(state with{Progress=replay.Progress},replay);Assert.Equal(0,replay.Progress!.AdmittedActions);
            Assert.Equal(f.RuntimeId,(await db.OrganizationArtifactConfigurations.SingleAsync(x=>x.ArtifactId==artifact.Id,ct)).IntegrationConnectionId);        }
        var claim=new ArtimationRecipeTestClaimRequest(Guid.NewGuid(),enrolled.Registration.ProtocolVersion,enrolled.Registration.ApplicationVersion,enrolled.Registration.BuildSha256,Guid.NewGuid());
        HttpContext Context(){var context=new DefaultHttpContext();ArtimationRunnerPrincipalValidator.BindRequest(context,enrolled.Principal);return context;}
        async Task<ArtimationRecipeTestLease?> Claim() {
            await using var scope=await f.ControlPlanes.OpenAsync(ct);return await RecipeRunner(f,scope.Db).ClaimAsync(Context(),f.Target,claim,ct);
        }
        var leases=await Task.WhenAll(Claim(),Claim()).WaitAsync(TimeSpan.FromSeconds(30),ct);
        Assert.All(leases,x=>Assert.NotNull(x));Assert.Single(leases,x=>!x!.WasReplay);Assert.Single(leases,x=>x!.WasReplay);
        Assert.Equal(leases[0] with{WasReplay=false},leases[1] with{WasReplay=false});var lease=leases[0]!;Assert.Equal(runId,lease.TestRunId);
        var body=new Arty.Api.Services.Artimation.ArtimationRunnerLeaseRequest(lease.LeaseToken,lease.ProtocolVersion,lease.ApplicationVersion,lease.BuildSha256);
        await using var control=await f.ControlPlanes.OpenAsync(ct);var testStorage=new ArtimationRecipeTestOutputStorage(f.Target);var service=RecipeRunner(f,control.Db,testStorage);
        var admitted=await service.AdmitNextAsync(Context(),f.Target,runId,lease.AttemptId,body,ct);var action=Assert.Single(admitted.Actions);
        Assert.Empty((await service.AdmitNextAsync(Context(),f.Target,runId,lease.AttemptId,body,ct)).Actions);
        ArtimationRecipeTestCompletion terminal;
        if(capture) {
            var instant=DateTime.UtcNow;var time=new DateTime(instant.Ticks-instant.Ticks%10+1,DateTimeKind.Utc);var hash=new string('a',64);var key=f.LiveScript!.Outputs[0].Key;
            var output=await service.BeginOutputAsync(Context(),f.Target,runId,lease.AttemptId,body,action.InvocationId,new(key,12,hash,time),ct);
            output=await service.RecordOutputPartAsync(Context(),f.Target,runId,lease.AttemptId,body,action.InvocationId,output.StageId,new(1,12,hash,"synthetic-etag"),ct);
            output=await service.CompleteOutputAsync(Context(),f.Target,runId,lease.AttemptId,body,action.InvocationId,output.StageId,output.ConcurrencyToken,ct);
            var file=new System.Text.Json.Nodes.JsonObject{["key"]=key,["kind"]="file",["fileName"]=output.Output!.FileName,["contentType"]=output.Output.ContentType,["bytes"]=12,["sha256"]=hash};
            ArtimationRecipeTestCaptureRules.Attach(file,action.AuthoringTest!,action.InvocationId,key,12,hash,time,output.StageId,output.Receipt!.ReceiptFingerprint);
            var payload=new System.Text.Json.Nodes.JsonObject{["manifest"]=new System.Text.Json.Nodes.JsonObject(),["script"]=new System.Text.Json.Nodes.JsonObject(),["connection"]=new System.Text.Json.Nodes.JsonObject(),["runner"]=new System.Text.Json.Nodes.JsonObject(),["outputs"]=new System.Text.Json.Nodes.JsonArray(file)}.ToJsonString();
            var outcome=new ArtimationNativeActionResult(action.InvocationId,action.InvocationConcurrencyToken,true,payload,null,null);
            Assert.Equal("Succeeded",(await service.ObserveAsync(Context(),f.Target,runId,lease.AttemptId,body,outcome,ct)).State);
            terminal=await service.CompleteAsync(Context(),f.Target,runId,lease.AttemptId,body,ct);
            await using var verify=f.OpenTenant();
            var reader=new ArtimationRecipeTestRunTenantService(verify,f.Authority,f.OutputProtector);
            var current=ArtimationRecipeTestRunTests.Context(f.UserId,f.Target);
            var state=await reader.GetAsync(f.Target,recipe,runId,current,ct);
            var stored=Assert.Single(state.Outputs!);Assert.Equal(output.StageId,stored.Id);
            Assert.NotNull(await reader.DownloadTestOutputAsync(f.Target,recipe,runId,stored.Id,current,testStorage,ct));
            Assert.Empty(await verify.ArtifactFiles.ToArrayAsync(ct));Assert.Empty(await verify.ArtifactVersions.ToArrayAsync(ct));
        } else if(script) {
            Assert.NotNull(action.PowerShell);Assert.Equal(f.LiveScript!.ScriptVersionId,action.PowerShell!.ScriptVersionId);
            await using(var db=f.OpenTenant()) {
                var run=await db.Set<ArtimationRecipeTestRun>().SingleAsync(ct);run.LeaseExpiresAtUtc=DateTime.UtcNow.AddSeconds(-1);run.ConcurrencyToken=Guid.NewGuid();await db.SaveChangesAsync(ct);
            }
            terminal=(await service.ReadSettlementAsync(Context(),f.Target,claim,ct))!;Assert.Equal("InDoubt",terminal.State);
        } else {
            var outcome=new ArtimationNativeActionResult(action.InvocationId,action.InvocationConcurrencyToken,true,"{\"result\":{\"os\":\"synthetic\"}}",null,null);
            Assert.Equal("Succeeded",(await service.ObserveAsync(Context(),f.Target,runId,lease.AttemptId,body,outcome,ct)).State);
            Assert.Equal("Succeeded",(await service.ObserveAsync(Context(),f.Target,runId,lease.AttemptId,body,outcome,ct)).State);
            terminal=await service.CompleteAsync(Context(),f.Target,runId,lease.AttemptId,body,ct);Assert.Equal("Succeeded",terminal.State);
            Assert.Equal(terminal,await service.CompleteAsync(Context(),f.Target,runId,lease.AttemptId,body,ct));
        }
        Assert.Equal(terminal,await service.ReadSettlementAsync(Context(),f.Target,claim,ct));
        await using(var final=f.OpenTenant()) {
            Assert.Single(await final.Set<ArtimationRecipeTestClaim>().ToArrayAsync(ct));Assert.Single(await final.Set<ArtimationRecipeTestInvocation>().ToArrayAsync(ct));
            Assert.Equal(!script,await final.ArtimationVersions.AnyAsync(x=>x.ArtimationDefinitionId==recipe,ct));Assert.Empty(await final.ArtimationActionInvocations.ToArrayAsync(ct));
            var foreign=Guid.NewGuid();await Assert.ThrowsAsync<PostgresException>(()=>final.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_recipe_test_claims SET \"TargetOrganizationId\"={foreign} WHERE \"TestRunId\"={runId}",ct));
            var migrations=final.Database.GetMigrations().ToArray();var index=Array.FindIndex(migrations,x=>x.EndsWith("_Step241KAuthenticatedRecipeTestRunner"));
            var blocked=await Assert.ThrowsAsync<PostgresException>(()=>final.GetService<IMigrator>().MigrateAsync(migrations[index-1],ct));Assert.Equal(PostgresErrorCodes.RaiseException,blocked.SqlState);
            Assert.Equal(terminal.State,(await final.Set<ArtimationRecipeTestRun>().SingleAsync(ct)).State);Assert.False(final.Database.HasPendingModelChanges());
        }
    });
}