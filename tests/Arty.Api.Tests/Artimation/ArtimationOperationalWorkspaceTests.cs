using Arty.Api.Data.Tenant.Artifacts;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationOperationalWorkspaceTests
{
    [Fact]
    public async Task Audit_includes_unpublished_automation_drafts_and_excludes_foreign_Customer_sources()
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target);
        var own=new ArtifactDefinition{Key="own.draft",SourceType="Customer",SourceOrganizationId=target,DraftDefinitionJson="{\"collectionMethod\":\"Automatic\"}"};
        var foreign=new ArtifactDefinition{Key="foreign.draft",SourceType="Customer",SourceOrganizationId=Guid.NewGuid(),DraftDefinitionJson=own.DraftDefinitionJson};
        db.AddRange(own,foreign,new ArtifactDefinitionAuditEvent{ArtifactDefinitionId=own.Id,EventType="artifact_definition.draft_saved"},
            new ArtifactDefinitionAuditEvent{ArtifactDefinitionId=foreign.Id,EventType="artifact_definition.draft_saved"});await db.SaveChangesAsync();
        var page=await new ArtimationOperationalWorkspaceService(db).AuditAsync(target,current,kind:"Automation");
        Assert.Equal(1,page.TotalCount);Assert.Equal(own.Id,Assert.Single(page.Items).ObjectId);
    }
    [Fact]
    public async Task Script_inventory_pages_only_direct_owned_metadata_and_never_content()
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target);
        db.AddRange(new ArtimationScriptDefinition{OwnerOrganizationId=target,SourceType="Organization",Key="alpha"},
            new ArtimationScriptDefinition{OwnerOrganizationId=target,SourceType="Provider",Key="beta"},
            new ArtimationScriptDefinition{OwnerOrganizationId=Guid.NewGuid(),SourceType="Organization",Key="foreign"});await db.SaveChangesAsync();
        var service=new ArtimationOperationalWorkspaceService(db);var page=await service.ScriptsAsync(target,current,take:1);
        Assert.Equal(2,page.TotalCount);Assert.Equal("alpha",Assert.Single(page.Items).Key);
        Assert.Equal("beta",Assert.Single((await service.ScriptsAsync(target,current,skip:1,take:1)).Items).Key);
        Assert.Equal(1,(await service.ScriptsAsync(target,current,query:"BETA",sort:"updated")).TotalCount);
        Assert.DoesNotContain("ciphertext",JsonSerializer.Serialize(page),StringComparison.OrdinalIgnoreCase);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>service.ScriptsAsync(target,current with{
            ActorOrganizationId=Guid.NewGuid(),AccessPath=AccessPath.ProviderDelegated,AccessGrantId=Guid.NewGuid()}));
    }
    [Fact]
    public async Task Audit_feed_is_scoped_sanitized_filterable_and_paged()
    {
        await using var db=Db();var target=Guid.NewGuid();var assessment=Guid.NewGuid();var current=Context(target);
        var now=DateTime.UtcNow;
        db.AddRange(Audit(target,null,"first",now),Audit(target,assessment,"second",now.AddSeconds(1)),
            Audit(Guid.NewGuid(),assessment,"foreign",now.AddSeconds(2)));await db.SaveChangesAsync();
        var service=new ArtimationOperationalWorkspaceService(db);var page=await service.AuditAsync(target,current,take:1);
        Assert.Equal(2,page.TotalCount);Assert.Equal("second",Assert.Single(page.Items).EventType);
        Assert.Equal("first",Assert.Single((await service.AuditAsync(target,current,skip:1,take:1)).Items).EventType);
        Assert.DoesNotContain("private-payload-marker",JsonSerializer.Serialize(page));
        var scoped=await service.AuditAsync(target,current with{AssessmentId=assessment});Assert.Equal(1,scoped.TotalCount);
        Assert.Equal(1,(await service.AuditAsync(target,current,eventType:"first",kind:"Artimation")).TotalCount);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>service.AuditAsync(Guid.NewGuid(),current));
    }
    [Fact]
    public async Task Settings_resolve_actual_registered_worker_and_Target_policy_without_invented_values()
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target);var service=new ArtimationOperationalWorkspaceService(db);
        var worker=new ArtimationRunScheduleWorkerOptions{IntervalSeconds=37,CandidateTimeoutSeconds=19};
        var defaults=await service.SettingsAsync(target,current,worker);Assert.False(defaults.HasConfiguredApplicabilityPolicy);
        Assert.Null(defaults.RequireTechnologyAssociations);Assert.Equal(37,defaults.ScheduleSweepIntervalSeconds);Assert.NotEmpty(defaults.Actions);
        var policy=new ArtifactApplicabilitySettings{TargetOrganizationId=target,RequireTechnologyAssociations=true};db.Add(policy);await db.SaveChangesAsync();
        var configured=await service.SettingsAsync(target,current,worker);Assert.True(configured.HasConfiguredApplicabilityPolicy);
        Assert.True(configured.RequireTechnologyAssociations);Assert.Equal(policy.ConcurrencyToken,configured.ApplicabilityConcurrencyToken);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>service.SettingsAsync(target,current with{AssessmentId=Guid.NewGuid()},worker));
    }
    [Fact]
    public async Task Runner_inventory_excludes_other_organizations_and_global_infrastructure()
    {
        await using var db=new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>().UseInMemoryDatabase("runner-workspace-"+Guid.NewGuid()).Options);
        var target=Guid.NewGuid();var current=Context(target);
        db.AddRange(new ArtimationRunnerRegistration{RunnerInstanceId=Guid.NewGuid(),RunnerType="Web",ScopeType="Organization",ScopeOrganizationId=target,ApplicationVersion="1.2.3"},
            new ArtimationRunnerRegistration{RunnerInstanceId=Guid.NewGuid(),RunnerType="Windows",ScopeType="Provider",ScopeOrganizationId=target,IsEnabled=false},
            new ArtimationRunnerRegistration{RunnerInstanceId=Guid.NewGuid(),RunnerType="Web",ScopeType="Organization",ScopeOrganizationId=Guid.NewGuid()},
            new ArtimationRunnerRegistration{RunnerInstanceId=Guid.NewGuid(),RunnerType="Web",ScopeType="Arty"});await db.SaveChangesAsync();
        var service=new ArtimationRunnerWorkspaceService(db);var page=await service.ListAsync(target,current,take:1);
        Assert.Equal(2,page.TotalCount);Assert.Equal("1.2.3",Assert.Single(page.Items).ApplicationVersion);
        Assert.False(Assert.Single(page.Items).WorkloadEnrolled);Assert.Equal(1,(await service.ListAsync(target,current,enabled:false)).TotalCount);
        await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>service.ListAsync(target,current with{ActorOrganizationId=Guid.NewGuid()}));
    }
    [Theory]
    [InlineData("runs")]
    [InlineData("audit")]
    [InlineData("scripts")]
    public async Task Missing_granular_permissions_deny_operational_reads(string kind)
    {
        await using var db=Db();var target=Guid.NewGuid();var current=Context(target) with{Permissions=new HashSet<string>{P.View,P.Manage}};
        var service=new ArtimationOperationalWorkspaceService(db);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async()=>{if(kind=="runs")await service.RunsAsync(target,current);
            else if(kind=="audit")await service.AuditAsync(target,current);else await service.ScriptsAsync(target,current);});
    }
    private static ActiveSecurityContext Context(Guid target)=>new(Guid.NewGuid(),target,target,null,AccessPath.DirectMember,null,null,
        new HashSet<string>{P.Automation.View,P.Automation.Edit,P.Script.View,P.Runs.View,P.Audit.View,P.Runner.Admin,
            ArtifactDefinitionPermissions.Manage,ArtyPermissions.Assessment.View});
    private static TenantDbContext Db()=>new(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase("operations-workspace-"+Guid.NewGuid()).Options);
    private static ArtimationAuditEvent Audit(Guid target,Guid? assessment,string type,DateTime time)=>new(){TargetOrganizationId=target,
        ActorOrganizationId=target,UserId=Guid.NewGuid(),AccessPath="DirectMember",AssessmentId=assessment,EventType=type,OccurredAtUtc=time,
        MetadataJson="{\"note\":\"private-payload-marker\"}"};
}