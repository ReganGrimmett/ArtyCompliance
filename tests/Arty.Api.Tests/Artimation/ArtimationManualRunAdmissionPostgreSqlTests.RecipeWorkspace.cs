using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_recipe_workspace_queries_translate_and_keep_exact_owner_history() => RunAsync(async (f, ct) =>
    {
        var actor = new ArtimationActorContext(f.UserId,f.Target,f.Target,"DirectMember",null,null);
        await using (var db=f.OpenTenant())
        {
            var service=new ArtimationRecipeTenantService(db);
            var root=await service.CreateAsync(new("workspace.recipe","Organization",f.Target,f.Target,actor),ct);
            var draft=new ArtimationRecipeDraft("Workspace Recipe",null,2,"Windows","microsoft.graph",
                """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""",
                ["Commercial"],["graph.microsoft.com"]);
            var validated=await service.ValidateWorkspaceDraftAsync(f.Target,root.Id,root.ConcurrencyToken,draft,actor,ct);
            var saved=await service.SaveDraftAsync(new(root.Id,root.ConcurrencyToken,draft,actor),ct);
            var version=await service.PublishAsync(new(root.Id,saved.ConcurrencyToken,actor),ct);
            await using var restart=f.OpenTenant(); var reads=new ArtimationRecipeTenantService(restart);
            var page=await reads.ListWorkspaceAsync(f.Target,actor,take:1,query:"WORKSPACE RECIPE",status:"Published",sort:"updated",cancellationToken:ct);
            Assert.Equal(1,page.TotalCount); Assert.Equal(root.Id,Assert.Single(page.Items).State.Id);
            var exact=await reads.GetWorkspaceVersionAsync(f.Target,root.Id,version.ArtimationVersionId,actor,ct);
            Assert.Equal(validated.RecipeFingerprint,exact.Version.Fingerprint);
            Assert.Equal(validated.ExecutablePlanFingerprint,exact.Version.ExecutablePlanFingerprint);
            var history=await reads.ListWorkspaceVersionsAsync(f.Target,root.Id,actor,0,1,ct);
            Assert.Equal(1,history.TotalCount); Assert.Equal(version.ArtimationVersionId,Assert.Single(history.Items).Version.ArtimationVersionId);
            Assert.False(restart.ChangeTracker.HasChanges()); Assert.False(restart.Database.HasPendingModelChanges());
            var foreign=Guid.NewGuid();
            await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>reads.GetWorkspaceAsync(foreign,root.Id,
                actor with {ActorOrganizationId=foreign,TargetOrganizationId=foreign},ct));
        }
    });
}
