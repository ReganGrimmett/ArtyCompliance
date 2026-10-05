using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_automation_workspace_reuses_publication_and_rolls_back_partial_creation()=>RunAsync(async(f,ct)=>
    {
        await SeedCaptureAssessmentAsync(f,ct);
        await using var db=f.OpenTenant();var permissions=f.Current.Permissions.ToHashSet();
        permissions.UnionWith([P.Automation.View,P.Automation.Edit,P.Automation.Publish,P.Automation.Deactivate,
            ArtifactDefinitionPermissions.Manage,ArtifactDefinitionPermissions.Publish]);
        var current=f.Current with{Permissions=permissions,ActorOrganizationId=f.Target,
            AccessPath=Arty.Domain.Security.AccessPath.DirectMember,AccessGrantId=null,Designation=null};
        var binding=await db.ArtifactDefinitionVersions.AsNoTracking().SingleAsync(x=>x.Id==f.ArtifactVersionId,ct);
        var node=await db.FrameworkNodes.SingleAsync(x=>x.Key=="evidence-objective",ct);
        node.IsAssessable=true;await db.SaveChangesAsync(ct);
        var frameworkId=await db.FrameworkVersions.Where(x=>x.Id==node.FrameworkVersionId).Select(x=>x.FrameworkId).SingleAsync(ct);
        var draft=new ArtifactDefinitionDraft("Workspace automation",null,"workspace.evidence","Required","Automatic",null,"{}",
            null,null,binding.ArtimationDefinitionId,binding.ArtimationVersionId,null,null,
            [new(frameworkId,node.FrameworkVersionId,node.LogicalNodeId,ArtifactDefinitionMappingScopes.Node)],[]);
        var service=new ArtimationAutomationWorkspaceService(db);
        var created=await service.CreateAsync(f.Target,"workspace.auto","Customer",draft,current,ct);
        var page=await service.DraftsAsync(f.Target,current,query:"workspace",take:1,ct:ct);
        Assert.Equal(1,page.TotalCount);Assert.Equal(created.Id,Assert.Single(page.Items).Id);
        var published=await service.PublishAsync(f.Target,created.Id,created.ConcurrencyToken,current,ct);
        Assert.Equal(1,published.VersionNumber);
        await Assert.ThrowsAsync<ArtifactDefinitionConcurrencyException>(()=>service.SaveAsync(f.Target,created.Id,created.ConcurrencyToken,draft,current,ct));
        var retired=await service.RetireAsync(f.Target,created.Id,published.ConcurrencyToken,current,ct);Assert.Equal("Retired",retired.Status);
        await using(var failed=f.OpenTenant())
        {
            var invalid=draft with{CustomFieldSchemaRegistryId=Guid.NewGuid(),CustomFieldSchemaVersionNumber=1};
            await Assert.ThrowsAsync<ArtifactDefinitionOperationValidationException>(()=>new ArtimationAutomationWorkspaceService(failed)
                .CreateAsync(f.Target,"workspace.rollback","Customer",invalid,current,ct));
        }
        await using var reloaded=f.OpenTenant();Assert.False(await reloaded.ArtifactDefinitions.AnyAsync(x=>x.Key=="workspace.rollback",ct));
        Assert.Equal("Retired",(await reloaded.ArtifactDefinitions.SingleAsync(x=>x.Id==created.Id,ct)).Status);
        Assert.False(reloaded.Database.HasPendingModelChanges());
    });
}