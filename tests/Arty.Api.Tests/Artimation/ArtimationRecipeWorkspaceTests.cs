using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRecipeWorkspaceTests
{
    [Fact]
    public async Task Owner_inventory_is_persisted_filtered_paged_and_excludes_foreign_sources()
    {
        var options = Options(); var owner = Guid.NewGuid(); var actor = Actor(owner);
        Guid firstId, secondId;
        await using (var db = new TenantDbContext(options))
        {
            var service = new ArtimationRecipeTenantService(db);
            firstId = (await service.CreateAsync(new("alpha-one", "Organization", owner, owner, actor))).Id;
            secondId = (await service.CreateAsync(new("alpha-two", "Provider", owner, owner, actor))).Id;
            await service.CreateAsync(new("zeta", "Organization", owner, owner, actor));
            var foreign = Guid.NewGuid();
            await service.CreateAsync(new("alpha-foreign", "Organization", foreign, foreign, Actor(foreign)));
        }
        await using var restart = new TenantDbContext(options);
        var reads = new ArtimationRecipeTenantService(restart);
        var page = await reads.ListWorkspaceAsync(owner, actor, take:1, query:" ALPHA ", status:"Draft");
        Assert.Equal(2, page.TotalCount); Assert.Equal(firstId, Assert.Single(page.Items).State.Id);
        var next = await reads.ListWorkspaceAsync(owner, actor, skip:1, take:1, query:"alpha");
        Assert.Equal(secondId, Assert.Single(next.Items).State.Id);
        var beyond = await reads.ListWorkspaceAsync(owner, actor, skip:50, take:1);
        Assert.Equal(3, beyond.TotalCount); Assert.Empty(beyond.Items);
        Assert.False(restart.ChangeTracker.HasChanges());
    }
    [Fact]
    public async Task Validation_does_not_mutate_and_exact_versions_remain_readable_after_retirement()
    {
        await using var db = new TenantDbContext(Options());
        var owner = Guid.NewGuid(); var actor = Actor(owner); var service = new ArtimationRecipeTenantService(db);
        var created = await service.CreateAsync(new("history", "Organization", owner, owner, actor));
        var audits = await db.ArtimationAuditEvents.CountAsync();
        var validated = await service.ValidateWorkspaceDraftAsync(owner, created.Id, created.ConcurrencyToken, Draft("First"), actor);
        Assert.True(validated.Valid); Assert.Equal(audits, await db.ArtimationAuditEvents.CountAsync());
        Assert.False(db.ChangeTracker.HasChanges());
        Assert.Null((await service.GetWorkspaceAsync(owner, created.Id, actor)).Draft);
        var saved = await service.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, Draft("First"), actor));
        Assert.Equal("First", (await service.GetWorkspaceAsync(owner, created.Id, actor)).Draft!.Name);
        var first = await service.PublishAsync(new(created.Id, saved.ConcurrencyToken, actor));
        Assert.Equal(validated.RecipeFingerprint, first.Fingerprint);
        Assert.Equal(validated.ExecutablePlanFingerprint, first.ExecutablePlanFingerprint);
        var root = (await service.GetWorkspaceAsync(owner, created.Id, actor)).Recipe.State;
        saved = await service.SaveDraftAsync(new(created.Id, root.ConcurrencyToken, Draft("Second"), actor));
        var second = await service.PublishAsync(new(created.Id, saved.ConcurrencyToken, actor));
        root = (await service.GetWorkspaceAsync(owner, created.Id, actor)).Recipe.State;
        await service.RetireAsync(new(created.Id, root.ConcurrencyToken, actor));
        var history = await service.ListWorkspaceVersionsAsync(owner, created.Id, actor, take:1);
        Assert.Equal(2, history.TotalCount); Assert.Equal(second.ArtimationVersionId, Assert.Single(history.Items).Version.ArtimationVersionId);
        var original = await service.GetWorkspaceVersionAsync(owner, created.Id, first.ArtimationVersionId, actor);
        Assert.Equal("First", original.Recipe.Name); Assert.Equal(first.Fingerprint, original.Version.Fingerprint);
        Assert.Equal(first.ExecutablePlanFingerprint, original.Version.ExecutablePlanFingerprint);
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.GetPublishedDescriptorAsync(created.Id, first.ArtimationVersionId));
        Assert.Equal("artimation.recipe.retired", denied.Code);
        Assert.Equal("Second", (await service.GetWorkspaceAsync(owner, created.Id, actor)).Recipe.Name);
    }
    [Fact]
    public async Task Foreign_recipe_version_and_stale_validation_are_rejected_without_writes()
    {
        await using var db = new TenantDbContext(Options()); var service = new ArtimationRecipeTenantService(db);
        var owner = Guid.NewGuid(); var foreign = Guid.NewGuid(); var actor = Actor(owner);
        var own = await service.CreateAsync(new("own", "Organization", owner, owner, actor));
        var other = await service.CreateAsync(new("foreign", "Organization", foreign, foreign, Actor(foreign)));
        var draft = await service.SaveDraftAsync(new(other.Id, other.ConcurrencyToken, Draft("Foreign"), Actor(foreign)));
        var version = await service.PublishAsync(new(other.Id, draft.ConcurrencyToken, Actor(foreign)));
        var count = await db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.GetWorkspaceAsync(owner, other.Id, actor));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.GetWorkspaceVersionAsync(owner, own.Id, version.ArtimationVersionId, actor));
        await Assert.ThrowsAsync<ArtimationValidationException>(() => service.ListWorkspaceAsync(owner, Actor(foreign)));
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => service.ValidateWorkspaceDraftAsync(owner, own.Id, Guid.NewGuid(), Draft("Stale"), actor));
        await Assert.ThrowsAsync<ArtimationValidationException>(() => service.ValidateWorkspaceDraftAsync(owner, own.Id, own.ConcurrencyToken,
            Draft("Invalid") with { RecipeJson="""{"graphVersion":2,"entryNodeId":"missing","nodes":[]}""" }, actor));
        Assert.Equal(count, await db.ArtimationAuditEvents.CountAsync()); Assert.False(db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData(-1,25,null,null,"key")]
    [InlineData(0,101,null,null,"key")]
    [InlineData(0,0,null,null,"key")]
    [InlineData(0,25,null,"Unknown","key")]
    [InlineData(0,25,null,null,"unbounded")]
    [InlineData(0,25,"too-long",null,"key")]
    public async Task Invalid_inventory_requests_are_bounded(int skip, int take, string? query, string? status, string sort)
    {
        await using var db = new TenantDbContext(Options()); var owner = Guid.NewGuid();
        if(query == "too-long") query = new string('x',257);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => new ArtimationRecipeTenantService(db)
            .ListWorkspaceAsync(owner, Actor(owner), skip, take, query, status, sort));
    }
    [Theory]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("external")]
    [InlineData("provider")]
    [InlineData("grant")]
    [InlineData("user")]
    [InlineData("missing-view")]
    [InlineData("legacy")]
    public void Authoring_requires_direct_owner_and_effective_granular_permission(string mutation)
    {
        var owner = Guid.NewGuid();
        var current = new ActiveSecurityContext(Guid.NewGuid(), owner, owner, null, AccessPath.DirectMember, null, null,
            new HashSet<string>{P.Automation.View,P.Automation.Edit});
        var allowed = ArtimationRecipeWorkspaceAuthority.RequireOwner(current, owner, P.Automation.Edit);
        Assert.Equal(owner, allowed.ActorOrganizationId);
        current = mutation switch {
            "target" => current with {TargetOrganizationId=Guid.NewGuid()},
            "actor" => current with {ActorOrganizationId=Guid.NewGuid()},
            "external" => current with {AccessPath=AccessPath.ExternalGrant,AccessGrantId=Guid.NewGuid()},
            "provider" => current with {AccessPath=AccessPath.ProviderDelegated,ActorOrganizationId=Guid.NewGuid(),AccessGrantId=Guid.NewGuid()},
            "grant" => current with {AccessGrantId=Guid.NewGuid()},
            "user" => current with {UserId=Guid.Empty},
            "missing-view" => current with {Permissions=new HashSet<string>{P.Automation.Edit}},
            _ => current with {Permissions=new HashSet<string>{P.View,P.Manage}} };
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationRecipeWorkspaceAuthority.RequireOwner(current, owner, P.Automation.Edit));
    }
    [Theory]
    [InlineData("actorOrganizationId")]
    [InlineData("ownerOrganizationId")]
    [InlineData("targetOrganizationId")]
    [InlineData("permissions")]
    public void Client_creation_cannot_supply_authority_fields(string field)
    {
        var json = JsonSerializer.Serialize(new Dictionary<string,object>{["key"]="recipe",["sourceType"]="Organization",[field]=Guid.NewGuid()});
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationRecipeEndpoints.CreateRecipeRequest>(json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
    [Fact]
    public void Production_routes_require_granular_owner_capabilities()
    {
        using var factory = new WebApplicationFactory<Program>(); _ = factory.CreateClient();
        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        var prefix = "/api/organizations/{organizationId:guid}/artimation/recipes";
        var expected = new[] {("GET","/capabilities",P.Automation.View),("PUT","/{recipeId:guid}/draft/checkpoint",P.Automation.Edit),("GET","",P.Automation.View),("GET","/{recipeId:guid}",P.Automation.View),
            ("GET","/{recipeId:guid}/draft",P.Automation.View),("GET","/{recipeId:guid}/versions",P.Automation.View),
            ("GET","/{recipeId:guid}/versions/{versionId:guid}",P.Automation.View),("POST","",P.Automation.Edit),
            ("PUT","/{recipeId:guid}/draft",P.Automation.Edit),("POST","/{recipeId:guid}/validate",P.Validation.Manage),("POST","/{recipeId:guid}/test-plans",P.Validation.Test),
            ("POST","/{recipeId:guid}/publish",P.Automation.Publish),("POST","/{recipeId:guid}/retire",P.Automation.Deactivate)};
        foreach(var (method,suffix,permission) in expected)
        {
            var endpoint = Assert.Single(routes, x => x.RoutePattern.RawText?.TrimEnd('/') == prefix+suffix &&
                x.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
            Assert.Contains(permission, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(x=>x.Policy));
        }
    }
    private static DbContextOptions<TenantDbContext> Options() => new DbContextOptionsBuilder<TenantDbContext>()
        .UseInMemoryDatabase("recipe-workspace-"+Guid.NewGuid()).Options;
    private static ArtimationActorContext Actor(Guid owner) => new(Guid.NewGuid(),owner,owner,"DirectMember",null,null);
    private static ArtimationRecipeDraft Draft(string name) => new(name,null,2,"Windows","microsoft.graph",
        """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""",
        ["Commercial"],["graph.microsoft.com"]);
}
