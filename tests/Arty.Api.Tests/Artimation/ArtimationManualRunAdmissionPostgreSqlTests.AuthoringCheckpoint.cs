using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_authoring_checkpoint_recovery_is_private_concurrent_and_non_executable() => RunAsync(async (f,ct) =>
    {
        var actor=new ArtimationActorContext(f.UserId,f.Target,f.Target,"DirectMember",null,null);
        var draft=new ArtimationRecipeDraft("Incomplete authoring",null,2,"Windows","microsoft.graph",
            """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"sequence","children":[]}]}""",
            ["Commercial"],["graph.microsoft.com"]);
        Guid id;Guid original;Guid checkpoint;
        await using(var db=f.OpenTenant()) {
            var service=new ArtimationRecipeTenantService(db);
            var created=await service.CreateAsync(new("authoring.checkpoint","Organization",f.Target,f.Target,actor),ct);
            id=created.Id;original=created.ConcurrencyToken;
            checkpoint=(await service.SaveAuthoringCheckpointAsync(f.Target,id,original,draft,actor,ct)).ConcurrencyToken;
        }
        await using(var restart=f.OpenTenant()) {
            var service=new ArtimationRecipeTenantService(restart);
            var recovered=await service.GetWorkspaceAsync(f.Target,id,actor,ct);
            Assert.Equal(checkpoint,recovered.Recipe.State.ConcurrencyToken);
            Assert.Equal(ArtimationGovernanceRules.NormalizeRecipeDraft(draft).RecipeJson,recovered.Draft!.RecipeJson);
            await Assert.ThrowsAsync<ArtimationConcurrencyException>(()=>service.SaveAuthoringCheckpointAsync(f.Target,id,original,draft,actor,ct));
            await Assert.ThrowsAsync<ArtimationValidationException>(()=>service.PublishAsync(new(id,checkpoint,actor),ct));
            Assert.False(await restart.ArtimationVersions.AnyAsync(x=>x.ArtimationDefinitionId==id,ct));
            var other=Guid.NewGuid();
            await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.GetWorkspaceAsync(other,id,actor with {ActorOrganizationId=other,TargetOrganizationId=other},ct));
            Assert.False(restart.ChangeTracker.HasChanges());Assert.False(restart.Database.HasPendingModelChanges());
        }
    });
}
