using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationRecipeTestPlanTests
{
    private static ArtimationActorContext Actor(Guid owner) => new(Guid.NewGuid(),owner,owner,"DirectMember",null,null);
    private static TenantDbContext Db() => new(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase("scope-"+Guid.NewGuid()).Options);
    private static ArtimationRecipeDraft Draft() => new("Scope draft",null,2,"Web","browser.service","""
      {"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"sequence","children":["a","b"]},
      {"id":"a","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#a"},
      {"id":"b","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#b"}]}
      """,["Commercial"],["example.test"]);
    [Fact]
    public async Task Planning_reads_the_exact_saved_owner_draft_without_creating_runtime_or_publication_state()
    {
        await using var db=Db();var owner=Guid.NewGuid();var actor=Actor(owner);var service=new ArtimationRecipeTenantService(db);
        var root=await service.CreateAsync(new("scoped-test","Organization",owner,owner,actor));
        var saved=await service.SaveAuthoringCheckpointAsync(owner,root.Id,root.ConcurrencyToken,Draft(),actor);
        var audits=await db.ArtimationAuditEvents.CountAsync();
        var preview=await service.PrepareWorkspaceTestPlanAsync(owner,root.Id,saved.ConcurrencyToken,"Step","a",actor);
        Assert.Equal(root.Id,preview.RecipeId);Assert.Equal(saved.ConcurrencyToken,preview.DraftConcurrencyToken);
        Assert.Equal(ArtimationFingerprint.ComputeRecipe(ArtimationGovernanceRules.NormalizeRecipeDraft(Draft())),preview.DraftFingerprint);
        Assert.Equal(new[]{"a"},preview.Scope.NodeIds);Assert.Equal(audits,await db.ArtimationAuditEvents.CountAsync());
        Assert.Empty(await db.ArtimationVersions.ToArrayAsync());Assert.Empty(await db.Set<ArtimationJob>().ToArrayAsync());
        Assert.Empty(await db.Set<ArtimationExecutionBinding>().ToArrayAsync());Assert.False(db.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task Planning_rejects_stale_tokens_foreign_owners_and_invalid_scopes_without_mutation()
    {
        await using var db=Db();var owner=Guid.NewGuid();var actor=Actor(owner);var service=new ArtimationRecipeTenantService(db);
        var root=await service.CreateAsync(new("scope-negative","Organization",owner,owner,actor));
        var saved=await service.SaveAuthoringCheckpointAsync(owner,root.Id,root.ConcurrencyToken,Draft(),actor);
        var foreign=Guid.NewGuid();var audits=await db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(()=>service.PrepareWorkspaceTestPlanAsync(owner,root.Id,Guid.NewGuid(),"Run",null,actor));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.PrepareWorkspaceTestPlanAsync(foreign,root.Id,saved.ConcurrencyToken,"Run",null,Actor(foreign)));
        await Assert.ThrowsAsync<ArtimationValidationException>(()=>service.PrepareWorkspaceTestPlanAsync(owner,root.Id,saved.ConcurrencyToken,"From","missing",actor));
        Assert.Equal(audits,await db.ArtimationAuditEvents.CountAsync());Assert.False(db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData("draft")][InlineData("targetOrganizationId")][InlineData("planFingerprint")][InlineData("succeeded")]
    public void Browser_cannot_supply_draft_authority_plan_or_success_in_a_scope_request(string property)
    {
        var json=$"{{\"expectedConcurrencyToken\":\"{Guid.NewGuid()}\",\"mode\":\"Run\",\"nodeId\":null,\"{property}\":true}}";
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<ArtimationRecipeEndpoints.TestPlanRequest>(json,new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
}
