using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Authority;
using Arty.Api.Services.Storage;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationInfrastructureDeploymentTests
{
    [Theory]
    [InlineData("missing")][InlineData("target")][InlineData("actor")][InlineData("grant")][InlineData("assessment")][InlineData("delegated")][InlineData("runner")][InlineData("view")]
    public async Task Plan_rejects_untrusted_authority_before_any_provisioning(string change)
    {
        await using var f=new Fixture();f.Security.Current=change switch{
            "missing"=>null,"target"=>f.Current with{TargetOrganizationId=Guid.NewGuid()},"actor"=>f.Current with{ActorOrganizationId=Guid.NewGuid()},
            "grant"=>f.Current with{AccessGrantId=Guid.NewGuid()},"assessment"=>f.Current with{AssessmentId=Guid.NewGuid()},"delegated"=>f.Current with{AccessPath=AccessPath.ProviderDelegated},
            "runner"=>f.Current with{Permissions=new HashSet<string>{ArtyPermissions.Deployment.View}},_=>f.Current with{Permissions=new HashSet<string>{ArtyPermissions.Artimation.Runner.Admin}}};
        var error=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.PlanAsync(f.Target,new(true,false,true),default));Assert.Equal(403,error.StatusCode);
        Assert.Empty(await f.Db.SecurityAuditEvents.ToArrayAsync());Assert.Empty(await f.Db.ArtimationRunnerRegistrations.ToArrayAsync());Assert.False(Directory.Exists(f.StateDirectory));
    }
    [Fact]
    public async Task Unsupported_host_and_unapproved_directory_are_truthful_blockers_without_side_effects()
    {
        await using var f=new Fixture();var plan=await f.Service.PlanAsync(f.Target,new(true,false,true),default);
        Assert.False(plan.CanDeploy);Assert.Equal(f.Target,plan.TargetOrganizationId);Assert.Contains(plan.Requirements,x=>x.Name=="Deployment host" && x.State=="BLOCKED");
        Assert.Contains(plan.Requirements,x=>x.Name=="Organization identity" && x.State=="BLOCKED");Assert.False(Directory.Exists(f.StateDirectory));
        var error=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.DeployAsync(f.Target,new(true,false,true),default));Assert.Equal(409,error.StatusCode);Assert.Empty(await f.Db.ArtimationRunnerRegistrations.ToArrayAsync());
    }
    [Fact]
    public async Task No_capability_and_missing_storage_privilege_cannot_begin_deployment()
    {
        await using var f=new Fixture();Assert.Equal(400,(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.PlanAsync(f.Target,new(false,false,false),default))).StatusCode);
        f.Security.Current=f.Current with{Permissions=new HashSet<string>{ArtyPermissions.Artimation.Runner.Admin,ArtyPermissions.Deployment.View,ArtyPermissions.Deployment.Manage}};
        Assert.Equal(403,(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.DeployAsync(f.Target,new(false,false,true),default))).StatusCode);Assert.False(Directory.Exists(f.StateDirectory));
    }
    [Theory]
    [InlineData("TargetOrganizationId")][InlineData("DirectoryTenantId")][InlineData("ApplicationId")][InlineData("Certificate")][InlineData("Script")][InlineData("StateDirectory")][InlineData("ApiBaseUri")][InlineData("BrowserRunnerInstances")]
    public void Deployment_dto_rejects_injected_scope_credentials_and_executor_inputs(string property)
    {
        var json="{\"Browser\":true,\"PowerShell\":false,\"EvidenceStorage\":true,\""+property+"\":\"injected\"}";
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<ArtimationInfrastructureEndpoints.DeploymentIntent>(json));
    }
    [Fact]
    public void Deployment_uses_independent_primary_and_warm_standby_browser_runners()
    {
        var slots=ArtimationInfrastructureDeploymentService.DeploymentRunnerSlots(new(true,true,false),new());
        Assert.Equal(new[]{("Web",1,"Web"),("Web",2,"Web-2"),("Windows",1,"Windows")},
            slots.Select(value=>(value.RunnerType,value.Slot,value.DirectoryName)).ToArray());
        Assert.Equal(slots.Count,slots.Select(value=>value.DirectoryName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
    [Theory]
    [InlineData(1,1)][InlineData(11,1)][InlineData(2,0)][InlineData(2,11)]
    public void Deployment_rejects_capacity_that_cannot_preserve_a_browser_standby(int browsers,int powerShell)
    {
        var options=new ArtimationInfrastructureOptions{BrowserRunnerInstances=browsers,PowerShellRunnerInstances=powerShell};
        var error=Assert.Throws<ArtimationRunnerWorkloadException>(()=>
            ArtimationInfrastructureDeploymentService.DeploymentRunnerSlots(new(true,true,false),options));
        Assert.Equal("artimation.deployment.runner_capacity_invalid",error.Code);
    }
    [Theory]
    [InlineData(0,false,false)][InlineData(1,false,false)][InlineData(1,true,true)][InlineData(60,true,false)][InlineData(-1,true,false)]
    public void Enrollment_timestamp_is_not_authenticated_runtime_health(int age,bool changedToken,bool expected)
    {
        var now=DateTime.UtcNow;var token=Guid.NewGuid();var heartbeat=now.AddSeconds(-age);
        Assert.Equal(expected,ArtimationInfrastructureDeploymentService.AuthenticatedHeartbeat(changedToken?Guid.NewGuid():token,heartbeat,token,now.AddMinutes(-2),now));
    }
    [Fact]
    public async Task Existing_workload_authentication_is_never_silently_replaced()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.com/{directory:D}/v2.0"});await f.Db.SaveChangesAsync();
        f.Configuration["ArtimationRunnerAuthentication:Enabled"]="true";f.Configuration["ArtimationRunnerAuthentication:AuthorityProfileKey"]="existing-production";
        var plan=await f.Service.PlanAsync(f.Target,new(true,false,false),default);
        Assert.Contains(plan.Requirements,item=>item.Name=="Workload authentication profile" && item.State=="BLOCKED");Assert.False(plan.CanDeploy);Assert.False(Directory.Exists(f.StateDirectory));
    }
    [Fact]
    public async Task Identity_inventory_classifies_collector_and_runner_and_blocks_shared_service_principal()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();var principal=Guid.NewGuid();var sourceId=Guid.NewGuid();var runnerId=Guid.NewGuid();
        f.Db.ApplicationUserSyncSources.Add(new ApplicationUserSyncSource{Id=sourceId,TargetOrganizationId=f.Target,IdentityProviderId=Guid.NewGuid(),EnterpriseApplicationId=principal,CurrentVersionNumber=1,CreatedAtUtc=DateTime.UtcNow,UpdatedAtUtc=DateTime.UtcNow});
        f.Db.ApplicationUserSyncSourceVersions.Add(new ApplicationUserSyncSourceVersion{SourceId=sourceId,TargetOrganizationId=f.Target,VersionNumber=1,IsEnabled=true,ConnectionId=Guid.NewGuid(),ConnectionVersionId=Guid.NewGuid(),ConnectionFingerprint=new string('a',64),DirectoryTenantId=directory,AuthorityIssuer="https://login.microsoftonline.com/"+directory.ToString("D")+"/v2.0",ServicePrincipalId=principal,ApplicationName="Arty Compliance Collector - Test",InitialRoleId=Guid.NewGuid(),InitialRoleName="Collector",RolePermissionsFingerprint=new string('b',64),RequestFingerprint=new string('c',64),Reason="Approved collector",AccessPath="DirectMember",CreatedAtUtc=DateTime.UtcNow});
        f.Db.ArtimationRunnerRegistrations.Add(new ArtimationRunnerRegistration{Id=runnerId,RunnerInstanceId=Guid.NewGuid(),RunnerType="Web",ScopeType="Organization",ScopeOrganizationId=f.Target,ApplicationVersion="1.0",BuildSha256=new string('d',64),ProtocolVersion=1,IsEnabled=true});
        f.Db.ArtimationRunnerWorkloadBindings.Add(new ArtimationRunnerWorkloadBinding{RunnerRegistrationId=runnerId,OrganizationIdentityProviderId=Guid.NewGuid(),AuthorityProfileKey="production",Issuer="https://login.microsoftonline.com/"+directory.ToString("D")+"/v2.0",TenantId=directory,ServicePrincipalObjectId=principal,ApplicationId=Guid.NewGuid(),IsEnabled=true});
        await f.Db.SaveChangesAsync();
        var inventory=await f.Service.ReadIdentityInventoryAsync(f.Target,default);
        Assert.True(inventory.HasCollision);Assert.Equal(2,inventory.Items.Count);Assert.Contains(inventory.Items,item=>item.Kind=="CollectorConnection" && item.Name=="Arty Compliance Collector - Test");Assert.Contains(inventory.Items,item=>item.Kind=="RunnerWorkload" && item.Name=="Secure browser runner");
        var plan=await f.Service.PlanAsync(f.Target,new(true,false,false),default);
        Assert.Contains(plan.Requirements,item=>item.Name=="Identity separation" && item.State=="BLOCKED");Assert.False(plan.CanDeploy);
    }
    [Theory]
    [InlineData("unstarted",true)][InlineData("missing",false)][InlineData("empty",false)][InlineData("changed",false)]
    [InlineData("heartbeat",false)][InlineData("lease",false)][InlineData("selectors",false)]
    public void Deployment_can_repair_only_its_unchanged_never_started_registration(string state,bool expected)
    {
        var token=Guid.NewGuid();Guid? baseline=state=="missing"?null:state=="empty"?Guid.Empty:state=="changed"?Guid.NewGuid():token;
        Assert.Equal(expected,ArtimationInfrastructureDeploymentService.CanRepairUnstartedRunner(token,baseline,
            state=="heartbeat",state=="lease",state=="selectors"));
    }
    private sealed class Fixture:IAsyncDisposable
    {
        public ArtyDbContext Db{get;}=new(new DbContextOptionsBuilder<ArtyDbContext>().UseInMemoryDatabase("infra-"+Guid.NewGuid()).Options);
        public Guid Target{get;}=Guid.NewGuid();public string StateDirectory{get;}=Path.Combine(Path.GetTempPath(),"arty-no-side-effects-"+Guid.NewGuid());
        public Microsoft.Extensions.Configuration.IConfigurationRoot Configuration{get;}
        public ActiveSecurityContext Current{get;}public CurrentSecurity Security{get;}public ArtimationInfrastructureDeploymentService Service{get;}
        public Fixture()
        {
            Current=new(Guid.NewGuid(),Target,Target,null,AccessPath.DirectMember,null,null,new HashSet<string>{ArtyPermissions.Artimation.Runner.Admin,ArtyPermissions.Deployment.View,ArtyPermissions.Deployment.Manage,ArtyPermissions.Storage.Manage});Security=new(){Current=Current};
            var config=new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection().Build();Configuration=config;var authority=new OrganizationDataAuthorityResolver(Db);var storage=new OrganizationStorageBindingResolver(Db,authority);
            var host=new TestHost();var managed=Options.Create(new ArtyManagedStorageOptions());var backend=new ArtyManagedArtifactObjectStorageBackend(managed,new EphemeralDataProtectionProvider(),TimeProvider.System,host);
            Service=new(Db,new TenantDbContextResolver(Db,config,Security),Security,authority,storage,Options.Create(new ArtimationInfrastructureOptions{StateDirectory=StateDirectory}),managed,host,config,new OptionsCache<JwtBearerOptions>(),new OptionsCache<ArtimationRunnerAuthenticationOptions>(),backend);
        }
        public ValueTask DisposeAsync()=>Db.DisposeAsync();
    }
    private sealed class CurrentSecurity:ICurrentSecurityContext
    {public ActiveSecurityContext? Current{get;set;}public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken ct=default)=>Task.FromResult(Current);}
    private sealed class TestHost:IHostEnvironment
    {public string EnvironmentName{get;set;}=Environments.Production;public string ApplicationName{get;set;}="Test";public string ContentRootPath{get;set;}=AppContext.BaseDirectory;public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();}
}
