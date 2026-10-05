using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationRecipeAuthoringTests
{
    [Fact]
    public void Catalog_uses_the_authoritative_protocol_and_action_descriptors()
    {
        var owner=Guid.NewGuid(); var catalog=ArtimationRecipeAuthoringCatalog.Read(Current(owner),owner);
        Assert.Equal(2,catalog.SchemaVersion); Assert.Equal(ArtimationWorkflowLimits.MaxNodes,catalog.MaximumNodes);
        Assert.Equal(ArtimationWorkflowNodeTypes.Authored.Order(),catalog.Nodes.Select(x=>x.Type));
        Assert.Same(ArtimationWorkflowActionCatalog.All,catalog.Actions);
        Assert.Equal(Arty.Application.Artimation.Recording.ArtimationRecordingRules.MaximumActions,catalog.MaximumRecordingActions);
        Assert.Same(Arty.Application.Artimation.Recording.ArtimationRecordingRules.ActionDescriptors,catalog.RecordingActions);
        Assert.DoesNotContain(catalog.RecordingActions,x=>x.ActionType=="script.invoke");
        Assert.Equal(Arty.Application.Artimation.Recording.ArtimationReferenceImageRules.MaximumBytes,catalog.MaximumReferenceImageBytes);
        Assert.Equal(ArtimationWorkflowLimits.MaxRetryAttempts,Assert.Single(catalog.Nodes.Single(x=>x.Type=="retry").Inputs,x=>x.Name=="maxAttempts").MaximumInteger);
        Assert.Contains(catalog.Nodes,x=>x.Type=="condition"&&x.Ports.Any(p=>p.Name=="falseNode"));
        Assert.Contains(catalog.Nodes,x=>x.Type=="switch"&&x.Ports.Any(p=>p.Name=="cases"&&p.Kind=="map"));
    }
    [Theory]
    [InlineData("actor")][InlineData("target")][InlineData("delegated")][InlineData("grant")][InlineData("permission")][InlineData("user")]
    public void Catalog_denies_untrusted_owner_context(string change)
    {
        var owner=Guid.NewGuid(); var current=Current(owner);
        current=change switch {
            "actor"=>current with {ActorOrganizationId=Guid.NewGuid()},
            "target"=>current with {TargetOrganizationId=Guid.NewGuid()},
            "delegated"=>current with {AccessPath=AccessPath.ProviderDelegated},
            "grant"=>current with {AccessGrantId=Guid.NewGuid()},
            "user"=>current with {UserId=Guid.Empty},
            _=>current with {Permissions=new HashSet<string>()} };
        Assert.Throws<UnauthorizedAccessException>(()=>ArtimationRecipeAuthoringCatalog.Read(current,owner));
    }
    [Fact]
    public async Task Incomplete_private_checkpoint_survives_restart_but_cannot_publish_or_validate()
    {
        var options=Options(); var owner=Guid.NewGuid(); var actor=Actor(owner); Guid id;Guid token;
        await using(var db=new TenantDbContext(options)) {
            var service=new ArtimationRecipeTenantService(db);
            var created=await service.CreateAsync(new("checkpoint","Organization",owner,owner,actor));id=created.Id;
            var saved=await service.SaveAuthoringCheckpointAsync(owner,id,created.ConcurrencyToken,Draft(),actor);token=saved.ConcurrencyToken;
            Assert.NotEqual(created.ConcurrencyToken,token);
            Assert.Empty(await db.ArtimationVersions.ToArrayAsync());
            await Assert.ThrowsAsync<ArtimationValidationException>(()=>service.ValidateWorkspaceDraftAsync(owner,id,token,Draft(),actor));
            await Assert.ThrowsAsync<ArtimationValidationException>(()=>service.PublishAsync(new(id,token,actor)));
        }
        await using(var restarted=new TenantDbContext(options)) {
            var read=await new ArtimationRecipeTenantService(restarted).GetWorkspaceAsync(owner,id,actor);
            Assert.Equal(token,read.Recipe.State.ConcurrencyToken);Assert.Equal(ArtimationGovernanceRules.NormalizeRecipeDraft(Draft()).RecipeJson,read.Draft!.RecipeJson);
            Assert.Empty(await restarted.ArtimationVersions.ToArrayAsync());
        }
    }
    [Fact]
    public async Task Checkpoint_rejects_secrets_stale_tokens_and_foreign_owner_without_mutation()
    {
        await using var db=new TenantDbContext(Options());var owner=Guid.NewGuid();var actor=Actor(owner);var service=new ArtimationRecipeTenantService(db);
        var created=await service.CreateAsync(new("safe","Organization",owner,owner,actor));var audits=await db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationValidationException>(()=>service.SaveAuthoringCheckpointAsync(owner,created.Id,created.ConcurrencyToken,Draft() with {RecipeJson="{\"password\":\"test-only\"}"},actor));
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(()=>service.SaveAuthoringCheckpointAsync(owner,created.Id,Guid.NewGuid(),Draft(),actor));
        var other=Guid.NewGuid();await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.SaveAuthoringCheckpointAsync(other,created.Id,created.ConcurrencyToken,Draft(),Actor(other)));
        Assert.Null((await service.GetWorkspaceAsync(owner,created.Id,actor)).Draft);Assert.Equal(audits,await db.ArtimationAuditEvents.CountAsync());Assert.False(db.ChangeTracker.HasChanges());
    }
    private static ActiveSecurityContext Current(Guid owner)=>new(Guid.NewGuid(),owner,owner,null,AccessPath.DirectMember,null,null,new HashSet<string>{ArtyPermissions.Artimation.Automation.View});
    private static ArtimationActorContext Actor(Guid owner)=>new(Guid.NewGuid(),owner,owner,"DirectMember",null,null);
    private static DbContextOptions<TenantDbContext> Options()=>new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase("authoring-"+Guid.NewGuid()).Options;
    private static ArtimationRecipeDraft Draft()=>new("Incomplete",null,2,"Web","browser.service","{\"graphVersion\":2,\"entryNodeId\":\"root\",\"nodes\":[{\"id\":\"root\",\"type\":\"sequence\",\"children\":[]}]}",["Commercial"],["example.test"]);
}
