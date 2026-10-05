using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationAutomationWorkspaceTests
{
    [Fact]
    public async Task Owned_drafts_reuse_governed_persistence_concurrency_and_retirement()
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target);var recipe=Recipe(target,"Organization");
        db.Add(recipe);await db.SaveChangesAsync();var service=new ArtimationAutomationWorkspaceService(db);
        var created=await service.CreateAsync(target,"workspace.auto","Customer",Draft(recipe),current);
        Assert.Equal(created.ConcurrencyToken,(await service.GetDraftAsync(target,created.Id,current)).ConcurrencyToken);
        var inventory=await service.DraftsAsync(target,current,query:"WORKSPACE",take:1);Assert.Equal(1,inventory.TotalCount);
        Assert.Equal(created.Id,Assert.Single(inventory.Items).Id);
        var saved=await service.SaveAsync(target,created.Id,created.ConcurrencyToken,Draft(recipe) with{Name="Changed"},current);
        await Assert.ThrowsAsync<ArtifactDefinitionConcurrencyException>(()=>service.SaveAsync(target,created.Id,created.ConcurrencyToken,Draft(recipe),current));
        var retired=await service.RetireAsync(target,created.Id,saved.ConcurrencyToken,current);Assert.Equal("Retired",retired.Status);
        Assert.Empty((await service.DraftsAsync(target,current)).Items);
        Assert.Contains(await db.ArtifactDefinitionAuditEvents.ToArrayAsync(),x=>x.EventType=="artifact_definition.retired");
    }
    [Fact]
    public async Task Legacy_partial_Artimation_draft_is_counted_and_readable_for_owner_repair()
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target);var recipe=Recipe(target,"Organization");
        var partial=Draft(recipe) with{CollectionMethod="Artimation",ArtimationDefinitionId=null,ArtimationVersionId=null};
        var root=new ArtifactDefinition{Key="legacy.partial",SourceType="Customer",SourceOrganizationId=target,
            DraftDefinitionJson=JsonSerializer.Serialize(partial,new JsonSerializerOptions(JsonSerializerDefaults.Web))};
        db.AddRange(recipe,root);await db.SaveChangesAsync();var service=new ArtimationAutomationWorkspaceService(db);
        var page=await service.DraftsAsync(target,current);Assert.Equal(1,page.TotalCount);Assert.Equal(root.Id,Assert.Single(page.Items).Id);
        Assert.Null((await service.GetDraftAsync(target,root.Id,current)).Draft!.ArtimationVersionId);
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>service.PublishAsync(target,root.Id,root.ConcurrencyToken,current));
        var repaired=await service.SaveAsync(target,root.Id,root.ConcurrencyToken,Draft(recipe),current);
        Assert.NotEqual(root.ConcurrencyToken,Guid.Empty);Assert.Equal(recipe.Versions.Single().Id,(await service.GetDraftAsync(target,repaired.Id,current)).Draft!.ArtimationVersionId);
    }
    [Theory]
    [InlineData("foreign-owner")]
    [InlineData("retired")]
    [InlineData("wrong-version")]
    [InlineData("no-plan")]
    [InlineData("manual")]
    public async Task Invalid_exact_source_binding_fails_before_persistence(string cause)
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target);var recipe=Recipe(target,"Organization");
        if(cause=="foreign-owner")recipe.OwnerOrganizationId=Guid.NewGuid();if(cause=="retired")recipe.Status="Retired";
        if(cause=="no-plan")recipe.Versions.Single().ExecutablePlanJson=null;
        db.Add(recipe);await db.SaveChangesAsync();var draft=Draft(recipe);
        if(cause=="wrong-version")draft=draft with{ArtimationVersionId=Guid.NewGuid()};if(cause=="manual")draft=draft with{CollectionMethod="Manual"};
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>new ArtimationAutomationWorkspaceService(db).CreateAsync(target,"denied.auto","Customer",draft,current));
        Assert.Empty(await db.ArtifactDefinitions.ToArrayAsync());
    }
    [Fact]
    public async Task Delegated_provider_uses_only_authenticated_source_owner_and_cannot_edit_other_source()
    {
        await using var db=Db();await using var ownerDb=Db();var target=Guid.NewGuid();var provider=Guid.NewGuid();
        var current=Context(target) with{ActorOrganizationId=provider,AccessPath=AccessPath.ProviderDelegated,AccessGrantId=Guid.NewGuid()};
        var recipe=Recipe(provider,"Provider");ownerDb.Add(recipe);await ownerDb.SaveChangesAsync();
        var service=new ArtimationAutomationWorkspaceService(db,ownerDb);
        var created=await service.CreateAsync(target,"provider.auto","Provider",Draft(recipe),current);
        Assert.Equal(provider,created.SourceOrganizationId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>service.CreateAsync(target,"wrong.customer","Customer",Draft(recipe),current));
        var foreign=current with{ActorOrganizationId=Guid.NewGuid()};
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.GetDraftAsync(target,created.Id,foreign));
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>new ArtimationAutomationWorkspaceService(db).SaveAsync(target,created.Id,created.ConcurrencyToken,Draft(recipe),current));
    }
    [Theory]
    [InlineData("target")]
    [InlineData("assessment")]
    [InlineData("manage")]
    [InlineData("publish")]
    [InlineData("actor")]
    public void Mutation_authority_is_server_derived_and_requires_both_capability_and_definition_governance(string cause)
    {
        var target=Guid.NewGuid();var current=Context(target);var permission=P.Automation.Edit;
        current=cause switch{"target"=>current with{TargetOrganizationId=Guid.NewGuid()},"assessment"=>current with{AssessmentId=Guid.NewGuid()},
            "actor"=>current with{ActorOrganizationId=Guid.NewGuid()},_=>current};
        if(cause is "manage" or "publish"){var permissions=current.Permissions.ToHashSet();permissions.Remove(cause=="manage"?ArtifactDefinitionPermissions.Manage:ArtifactDefinitionPermissions.Publish);current=current with{Permissions=permissions};}
        if(cause=="publish")permission=P.Automation.Publish;
        Assert.Throws<UnauthorizedAccessException>(()=>ArtimationAutomationWorkspaceService.RequireMutation(current,target,permission));
    }
    private static TenantDbContext Db()=>new(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase("automation-workspace-"+Guid.NewGuid()).Options);
    private static ActiveSecurityContext Context(Guid target)=>new(Guid.NewGuid(),target,target,null,AccessPath.DirectMember,null,null,
        new HashSet<string>{P.Automation.View,P.Automation.Edit,P.Automation.Publish,P.Automation.Deactivate,ArtifactDefinitionPermissions.Manage,ArtifactDefinitionPermissions.Publish});
    private static ArtimationDefinition Recipe(Guid owner,string type)
    {
        var root=new ArtimationDefinition{OwnerOrganizationId=owner,SourceType=type,Key="owned.recipe",Status="Published",CurrentPublishedVersionNumber=1};
        root.Versions.Add(new(){ArtimationDefinitionId=root.Id,VersionNumber=1,Name="Recipe",ExecutablePlanJson="{}",ExecutablePlanFingerprint=new string('a',64),Fingerprint=new string('b',64)});return root;
    }
    private static ArtifactDefinitionDraft Draft(ArtimationDefinition recipe)=>new("Automation",null,"workspace.evidence","Required","Automatic",null,"{}",
        null,null,recipe.Id,recipe.Versions.Single().Id,null,null,[],[]);
}