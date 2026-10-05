using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_workspace_published_inventory_and_overview_translate_with_exact_Target_binding()=>RunAsync(async(f,ct)=>
    {
        await using var db=f.OpenTenant();var permissions=f.Current.Permissions.ToHashSet();
        permissions.UnionWith([P.Automation.View,P.Runs.View,ArtyPermissions.Artifact.View,ArtyPermissions.Assessment.View]);
        var current=f.Current with{Permissions=permissions};var reads=new ArtimationTargetWorkspaceService(db);
        var page=await reads.AutomationsAsync(f.Target,current,take:1,query:"manual",sort:"name",ct:ct);
        var item=Assert.Single(page.Items);Assert.Equal(f.ArtifactId,item.ArtifactDefinitionId);
        Assert.Equal(f.ArtifactVersionId,item.ArtifactDefinitionVersionId);Assert.Equal(f.RecipeVersionId,item.RecipeVersionId);
        var overview=await reads.OverviewAsync(f.Target,current,ct);Assert.Equal(1,overview.AutomationCount);Assert.Equal(0,overview.RunCount); Assert.Equal(0,overview.FailedRunCount); Assert.Equal(0,overview.RetryingRunCount); Assert.Null(overview.NextSchedule);
        Assert.Equal(item,await reads.AutomationAsync(f.Target,f.ArtifactId,f.ArtifactVersionId,current,ct));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>reads.OverviewAsync(Guid.NewGuid(),current,ct));
        Assert.False(db.ChangeTracker.HasChanges());
    });
    [Fact]
    public Task PostgreSql_workspace_coverage_and_freshness_read_genuine_independent_quarantined_capture_versions()=>
        RunLiveOutputAsync(async(f,action,staging,ct)=>
        {
            await using var provider=f.Open();
            var storage=await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target,f.StorageId,f.StorageHash,ct);
            var consumer=new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes,TimeProvider.System),f.Scopes(),f.Quota(),storage.Storage);
            await CompleteCapturedJobAsync(f,action,staging,ct,consumer);
            await using var db=f.Open();var permissions=f.Source.Current.Permissions.ToHashSet();
            permissions.UnionWith([P.Automation.View,P.Evidence.View,ArtyPermissions.Artifact.View,ArtyPermissions.Assessment.View]);
            var current=f.Source.Current with{Permissions=permissions,AssessmentId=f.Source.EvidenceAssessmentId};
            var reads=new ArtimationTargetWorkspaceService(db);
            var coverage=await reads.CoverageAsync(f.Source.Target,current,ct:ct);
            Assert.Equal(1,coverage.TotalCount);var requirement=Assert.Single(coverage.Items);
            Assert.NotNull(requirement.ArtifactId);Assert.NotNull(requirement.ArtifactVersionId);Assert.Equal("Quarantined",requirement.StorageState);
            var freshness=await reads.FreshnessAsync(f.Source.Target,current,ct:ct);
            Assert.Equal(2,freshness.TotalCount);Assert.All(freshness.Items,x=>{Assert.NotNull(x.ArtifactVersionId);Assert.Equal("Quarantined",x.StorageState);});
            Assert.Contains(freshness.Items,x=>x.ArtifactVersionId==requirement.ArtifactVersionId);
            Assert.Equal(2,(await reads.OverviewAsync(f.Source.Target,current,ct)).EvidenceCount);
            Assert.False(db.ChangeTracker.HasChanges());Assert.False(db.Database.HasPendingModelChanges());
        },multiple:true,assessment:true);
}
