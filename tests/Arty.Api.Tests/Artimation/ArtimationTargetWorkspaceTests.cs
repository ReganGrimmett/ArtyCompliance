using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationTargetWorkspaceTests
{
    private static readonly DateTime AsOf=new(2026,10,4,12,0,0,DateTimeKind.Utc);
    private sealed class Clock : TimeProvider {public override DateTimeOffset GetUtcNow()=>new(AsOf);}
    [Fact]
    public async Task Published_inventory_has_actual_counts_exact_recipe_pins_and_permission_filtered_overview()
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target);
        var first=Definition(target,"alpha","Automatic");var second=Definition(target,"beta","Artimation");
        var manual=Definition(target,"manual","Manual");var foreign=Definition(Guid.NewGuid(),"foreign","Automatic");
        db.AddRange(first,second,manual,foreign);await db.SaveChangesAsync();
        var reads=new ArtimationTargetWorkspaceService(db,new Clock());
        var page=await reads.AutomationsAsync(target,current,take:1);
        Assert.Equal(2,page.TotalCount);var item=Assert.Single(page.Items);Assert.Equal(first.Id,item.ArtifactDefinitionId);
        Assert.Equal(first.Versions.Single().ArtimationVersionId,item.RecipeVersionId);Assert.False(item.CanConfigure);
        var next=await reads.AutomationsAsync(target,current,skip:1,take:1);Assert.Equal(second.Id,Assert.Single(next.Items).ArtifactDefinitionId);
        var filtered=await reads.AutomationsAsync(target,current,query:"BETA",sort:"name");Assert.Equal(1,filtered.TotalCount);
        var overview=await reads.OverviewAsync(target,current);Assert.Equal(2,overview.AutomationCount);Assert.Equal(AsOf,overview.AsOfUtc);
        Assert.Null(overview.RunCount);Assert.Null(overview.ConnectionCount);Assert.Equal(0,overview.EvidenceCount);Assert.Equal(0,overview.ScheduleCount);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>reads.AutomationAsync(target,
            foreign.Id,foreign.Versions.Single().Id,current));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>reads.OverviewAsync(Guid.NewGuid(),current));
    }
    [Fact]
    public async Task Assessment_inventory_uses_exact_historical_definition_and_freshness_uses_pinned_version()
    {
        await using var db=Db();var target=Guid.NewGuid();var assessment=Guid.NewGuid();var current=Context(target,assessment);
        var root=Definition(target,"evidence","Automatic");var old=root.Versions.Single();
        var newer=new ArtifactDefinitionVersion{ArtifactDefinitionId=root.Id,VersionNumber=2,Name="Future private name",
            CollectionMethod="Automatic",ArtimationDefinitionId=old.ArtimationDefinitionId,ArtimationVersionId=Guid.NewGuid(),Fingerprint=new string('b',64)};
        root.CurrentPublishedVersionNumber=2;root.Versions.Add(newer);
        var artifact=Artifact(target,assessment,"Visible");var version=Version(artifact,1,"Quarantined",AsOf.AddDays(-1));
        var latest=Version(artifact,2,"Released",AsOf.AddDays(1));artifact.CurrentVersionId=latest.Id;
        var requirement=new AssessmentArtifactRequirement{AssessmentId=assessment,ArtifactDefinitionId=root.Id,
            ArtifactDefinitionVersionId=old.Id,ArtifactId=artifact.Id,Name="Required evidence",CollectionMethod="Automatic"};
        db.AddRange(root,artifact,version,latest,requirement,new AssessmentArtifactAssociation{AssessmentId=assessment,ArtifactId=artifact.Id,
            ArtifactOwnerOrganizationId=target,ArtifactVersionId=version.Id,LinkedByUserId=current.UserId});await db.SaveChangesAsync();
        var reads=new ArtimationTargetWorkspaceService(db,new Clock());
        var inventory=await reads.AutomationsAsync(target,current);Assert.Equal(old.Id,Assert.Single(inventory.Items).ArtifactDefinitionVersionId);
        Assert.DoesNotContain("Future private name",System.Text.Json.JsonSerializer.Serialize(inventory));
        var freshness=Assert.Single((await reads.FreshnessAsync(target,current)).Items);
        Assert.Equal(version.Id,freshness.ArtifactVersionId);Assert.Equal("Stale",freshness.FreshnessState);Assert.Equal("Quarantined",freshness.StorageState);
        var coverage=Assert.Single((await reads.CoverageAsync(target,current)).Items);
        Assert.Equal(version.Id,coverage.ArtifactVersionId);Assert.Equal("Quarantined",coverage.StorageState);
    }
    [Fact]
    public async Task Sensitive_foreign_deleted_archived_and_inactive_evidence_do_not_leak_into_counts()
    {
        await using var db=Db();var target=Guid.NewGuid();var assessment=Guid.NewGuid();var current=Context(target,assessment);
        var visible=Artifact(target,assessment,"Visible");var restricted=Artifact(target,assessment,"Restricted");restricted.AccessClassification="Restricted";
        var privateArtifact=Artifact(target,assessment,"Provider private");privateArtifact.AccessClassification="ProviderProprietary";
        var foreign=Artifact(Guid.NewGuid(),assessment,"Foreign");var inactive=Artifact(target,assessment,"Inactive");
        var deleted=Artifact(target,assessment,"Deleted");deleted.IsDeleted=true;deleted.DeletedAtUtc=AsOf;
        var archived=Artifact(target,assessment,"Archived");archived.IsArchived=true;
        db.AddRange(visible,restricted,privateArtifact,foreign,inactive,deleted,archived,new AssessmentArtifactAssociation{
            AssessmentId=assessment,ArtifactId=inactive.Id,ArtifactOwnerOrganizationId=target,IsActive=false,LinkedByUserId=current.UserId});
        await db.SaveChangesAsync();var reads=new ArtimationTargetWorkspaceService(db,new Clock());
        var page=await reads.FreshnessAsync(target,current);Assert.Equal(1,page.TotalCount);Assert.Equal(visible.Id,Assert.Single(page.Items).ArtifactId);
        Assert.Equal("Missing",Assert.Single(page.Items).FreshnessState);
        Assert.Equal(0,(await reads.OverviewAsync(target,current)).EvidenceCount);
        var denied=current with{Permissions=new HashSet<string>{P.Automation.View,ArtyPermissions.Artifact.View,ArtyPermissions.Assessment.View}};
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>reads.FreshnessAsync(target,denied));
        Assert.Null((await reads.OverviewAsync(target,denied)).EvidenceCount);
    }
    [Theory]
    [InlineData("target")]
    [InlineData("user")]
    [InlineData("actor")]
    [InlineData("external")]
    [InlineData("grant")]
    [InlineData("assessment-permission")]
    [InlineData("permission")]
    public void Workspace_authority_rejects_unsafe_context(string change)
    {
        var target=Guid.NewGuid();var current=Context(target,Guid.NewGuid());
        current=change switch{"target"=>current with{TargetOrganizationId=Guid.NewGuid()},"user"=>current with{UserId=Guid.Empty},
            "actor"=>current with{ActorOrganizationId=Guid.NewGuid()},"external"=>current with{AccessPath=AccessPath.ExternalGrant,AccessGrantId=Guid.NewGuid()},
            "grant"=>current with{AccessGrantId=Guid.NewGuid()},"assessment-permission"=>current with{Permissions=new HashSet<string>{P.Automation.View}},
            _=>current with{Permissions=new HashSet<string>{P.Manage,P.View}}};
        Assert.Throws<UnauthorizedAccessException>(()=>ArtimationWorkspaceAuthority.Require(current,target,P.Automation.View));
    }
    [Fact]
    public void Retired_placeholder_controllers_are_not_production_endpoints()
    {
        using var factory=new WebApplicationFactory<Program>();_=factory.CreateClient();
        var routes=factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToArray();
        foreach(var legacy in new[]{"api/artimation/runners","api/artimation/assessments/{assessmentId:guid}/executions","api/artimation/executions/{executionId:guid}/capture"})
            Assert.DoesNotContain(routes,x=>x.RoutePattern.RawText?.Trim('/')==legacy);
        Assert.DoesNotContain(routes,x=>x.RoutePattern.RawText?.Trim('/')=="api/assessments/{assessmentId:guid}/artimation");
        Assert.Null(factory.Services.GetService<Arty.Application.Artimation.IArtimationAutomationService>());
        Assert.Null(factory.Services.GetService<Arty.Application.Artimation.IArtimationWorkspaceReadService>());
        Assert.Null(factory.Services.GetService<Arty.Application.Artimation.IAssessmentArtimationService>());
        Assert.Contains(routes,x=>x.RoutePattern.RawText=="/api/organizations/{organizationId:guid}/artimation/overview");
    }
    private static ActiveSecurityContext Context(Guid target,Guid? assessment=null)=>new(Guid.NewGuid(),target,target,assessment,
        AccessPath.DirectMember,null,null,new HashSet<string>{P.Automation.View,ArtyPermissions.Artifact.View,
            ArtyPermissions.Assessment.View,P.Evidence.View});
    private static TenantDbContext Db()=>new(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase("target-workspace-"+Guid.NewGuid()).Options);
    private static ArtifactDefinition Definition(Guid owner,string key,string method)
    {
        var root=new ArtifactDefinition{Key=key,SourceType="Customer",SourceOrganizationId=owner,Status="Published",CurrentPublishedVersionNumber=1};
        root.Versions.Add(new(){ArtifactDefinitionId=root.Id,VersionNumber=1,Name=key,CollectionMethod=method,
            ArtimationDefinitionId=Guid.NewGuid(),ArtimationVersionId=Guid.NewGuid(),Fingerprint=new string('a',64)});return root;
    }
    private static Artifact Artifact(Guid owner,Guid assessment,string name)=>new(){OwnerOrganizationId=owner,AssessmentId=assessment,
        Name=name,CollectionMethod="Artimation",CreatedAtUtc=AsOf};
    private static ArtifactVersion Version(Artifact artifact,int number,string storage,DateTime fresh)=>new(){ArtifactId=artifact.Id,
        VersionNumber=number,StorageState=storage,EvidenceObservedAtUtc=AsOf.AddDays(-2),FreshUntilUtc=fresh,ExpiresAtUtc=AsOf.AddDays(10)};
}
