using Azure.Core;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Deployment;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Deployment;
using Arty.Api.Services.Authority;
using Arty.Api.Services.Storage;
using Arty.Application.Deployment;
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
    [Fact]
    public async Task Production_control_plane_uses_bearer_identity_exact_target_headers_and_verified_receipt()
    {
        var production=ProductionOptions("Commercial");var options=new ArtimationInfrastructureOptions{DeploymentProfile="ProductionControlPlane",Production=production};
        var command=new ArtimationProductionInfrastructureCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"Commercial","approved-region",true,false,2,0,false,"1.2.3",new string('a',64),"https://api.example/");
        var handler=new CallbackHandler(async request=>
        {
            Assert.Equal(HttpMethod.Post,request.Method);Assert.Equal(new Uri("https://control.example/deployments"),request.RequestUri);Assert.Equal("Bearer",request.Headers.Authorization!.Scheme);Assert.Equal("test-token",request.Headers.Authorization.Parameter);
            Assert.Equal(command.TargetOrganizationId.ToString("D"),Assert.Single(request.Headers.GetValues("X-Arty-Target-Organization")));Assert.Equal(command.DeploymentId.ToString("D"),Assert.Single(request.Headers.GetValues("X-Arty-Deployment-Id")));
            var hash=Assert.Single(request.Headers.GetValues("X-Arty-Request-Sha256"));var envelope=await request.Content!.ReadFromJsonAsync<JsonElement>();Assert.Equal(hash,envelope.GetProperty("requestSha256").GetString());
            return new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new ArtimationProductionInfrastructureResult(command.TargetOrganizationId,command.DeploymentId,"Initializing",hash,new string('b',64),true,true,false))};
        });
        var adapter=new ArtimationProductionInfrastructureControlPlane(Options.Create(options),new SingleClientFactory(handler),new StaticTokenProvider());
        var result=await adapter.DeployAsync(command,default);Assert.Equal("Initializing",result.State);Assert.Equal(new string('b',64),result.ReceiptSha256);
    }
    [Fact]
    public async Task Production_control_plane_rejects_foreign_or_weakened_receipt()
    {
        var production=ProductionOptions("Commercial");var options=new ArtimationInfrastructureOptions{DeploymentProfile="ProductionControlPlane",Production=production};
        var command=new ArtimationProductionInfrastructureCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"Commercial","approved-region",true,false,2,0,false,"1.2.3",new string('a',64),"https://api.example/");
        var handler=new CallbackHandler(request=>
        {
            var hash=Assert.Single(request.Headers.GetValues("X-Arty-Request-Sha256"));return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new ArtimationProductionInfrastructureResult(Guid.NewGuid(),command.DeploymentId,"Initializing",hash,new string('b',64),false,false,false))});
        });
        var adapter=new ArtimationProductionInfrastructureControlPlane(Options.Create(options),new SingleClientFactory(handler),new StaticTokenProvider());
        var error=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>adapter.DeployAsync(command,default));Assert.Equal("artimation.deployment.production_receipt_invalid",error.Code);
    }    [Fact]
    public async Task Production_profile_deploys_and_verifies_target_scoped_warm_runner_capacity_without_local_host_state()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();ConfigureProduction(f,"Commercial");
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.com/{directory:D}/v2.0"});await f.Db.SaveChangesAsync();
        var intent=new ArtimationInfrastructureIntent(true,true,false);var plan=await f.Service.PlanAsync(f.Target,intent,default);
        Assert.True(plan.CanDeploy);Assert.Equal("ARTY production control plane",plan.Profile);Assert.Contains(plan.Requirements,item=>item.Name=="Production control plane"&&item.State=="READY");
        var deployed=await f.Service.DeployAsync(f.Target,intent,default);Assert.Equal("Initializing",deployed.State);Assert.Single(f.ProductionControlPlane.Deployments);Assert.False(Directory.Exists(f.StateDirectory));
        var command=f.ProductionControlPlane.Deployments[0];Assert.Equal(f.Target,command.TargetOrganizationId);Assert.Equal(directory,command.DirectoryTenantId);Assert.Equal(2,command.BrowserRunnerInstances);Assert.Equal(1,command.PowerShellRunnerInstances);
        var verified=await f.Service.TestAsync(f.Target,deployed.DeploymentId,default);Assert.Equal("Active",verified.State);Assert.Single(f.ProductionControlPlane.Verifications);
        Assert.Contains(await f.Db.SecurityAuditEvents.ToArrayAsync(),item=>item.EventType=="artimation.infrastructure.production_requested"&&item.Reason!.Contains("ReceiptSha256="));
        Assert.Contains(await f.Db.SecurityAuditEvents.ToArrayAsync(),item=>item.EventType=="artimation.infrastructure.configuration_verified"&&item.Reason!.Contains("ProductionControlPlane=True"));
    }
    [Fact]
    public async Task Production_profile_blocks_unimplemented_evidence_binding_and_never_calls_control_plane()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();ConfigureProduction(f,"USGovernment");
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.us/{directory:D}/v2.0"});await f.Db.SaveChangesAsync();
        var intent=new ArtimationInfrastructureIntent(true,false,true);var plan=await f.Service.PlanAsync(f.Target,intent,default);
        Assert.False(plan.CanDeploy);Assert.Contains(plan.Requirements,item=>item.Name=="ARTY evidence storage"&&item.State=="BLOCKED");
        Assert.Equal(409,(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.DeployAsync(f.Target,intent,default))).StatusCode);Assert.Empty(f.ProductionControlPlane.Deployments);
    }
    [Fact]
    public async Task Production_profile_installs_verified_hosted_adapter_with_defender_and_backup_receipt()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();ConfigureProduction(f,"Commercial");ConfigureEvidenceStorage(f);
        f.Db.TenantDatabases.Add(new(){OrganizationId=f.Target,DatabaseName=TenantDatabaseConventions.GetDatabaseName(f.Target),ServerHost="localhost",ProvisioningStatus=TenantProvisioningStatuses.Provisioned});
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.com/{directory:D}/v2.0"});await f.Db.SaveChangesAsync();
        var intent=new ArtimationInfrastructureIntent(false,false,true);var plan=await f.Service.PlanAsync(f.Target,intent,default);
        Assert.True(plan.CanDeploy);Assert.Contains(plan.Requirements,item=>item.Name=="ARTY evidence storage"&&item.State=="READY");
        var deployed=await f.Service.DeployAsync(f.Target,intent,default);Assert.Equal("Initializing",deployed.State);
        var command=Assert.Single(f.ProductionControlPlane.Deployments);Assert.NotNull(command.Storage);Assert.Equal("default",command.Storage.BindingKey);Assert.True(command.EvidenceStorage);
        var binding=await f.Db.OrganizationStorageBindings.SingleAsync();Assert.Equal(ArtifactStorageProviderKinds.RemoteAdapter,binding.ProviderKind);Assert.Equal(OrganizationStorageBindingKinds.Hosted,binding.BindingKind);Assert.Equal("secretref:arty:production-storage-adapter",binding.CredentialReference);Assert.Equal($"organizations/{f.Target:N}",binding.RootPrefix);
        Assert.Contains(await f.Db.OrganizationStorageBindingEvents.ToArrayAsync(),item=>item.EventType=="HostedProductionProviderInstalled"&&item.Reason!.Contains("DefenderReady=True"));
        Assert.Equal("Active",(await f.Service.TestAsync(f.Target,deployed.DeploymentId,default)).State);var firstVerification=Assert.Single(f.ProductionControlPlane.Verifications);Assert.NotNull(firstVerification.VerificationChallenge);
        Assert.Contains(await f.Db.SecurityAuditEvents.ToArrayAsync(),item=>item.EventType=="artimation.infrastructure.configuration_verified"&&item.Reason!.Contains("RecoveryReceiptSha256="));
        Assert.Equal("Active",(await f.Service.TestAsync(f.Target,deployed.DeploymentId,default)).State);Assert.Equal(2,f.ProductionControlPlane.Verifications.Count);Assert.NotEqual(firstVerification.VerificationChallenge,f.ProductionControlPlane.Verifications[1].VerificationChallenge);
        f.InfrastructureOptions.Production.EvidenceStorage.BackupPolicyReference="policyref:changed-backup";var changed=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.TestAsync(f.Target,deployed.DeploymentId,default));Assert.Equal("artimation.deployment.production_profile_changed",changed.Code);
    }
    [Fact]
    public async Task Production_profile_verifies_existing_byos_binding_without_rewriting_it()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();ConfigureProduction(f,"Commercial");ConfigureEvidenceStorage(f);f.InfrastructureOptions.Production.EvidenceStorage.HostedAdapterBaseUri=string.Empty;f.InfrastructureOptions.Production.EvidenceStorage.HostedAdapterCredentialReference=string.Empty;f.InfrastructureOptions.Production.EvidenceStorage.HostedAllowedObjectHosts=[];var bindingId=Guid.NewGuid();
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.com/{directory:D}/v2.0"});
        var instance=new OrganizationDataInstance{Id=Guid.NewGuid(),OrganizationId=f.Target,HostingModel=Arty.Application.ProviderOperations.OrganizationDataHostingModels.OrganizationManaged,Purpose=Arty.Application.ProviderOperations.OrganizationDataInstancePurposes.Working,LifecycleState=Arty.Application.ProviderOperations.OrganizationDataInstanceLifecycleStates.Ready,ServerHost="byos-db.example",DatabaseName="tenant_byos",StorageBindingKey="byos"};
        f.Db.OrganizationDataInstances.Add(instance);f.Db.OrganizationAuthorityStates.Add(new(){OrganizationId=f.Target,CurrentInstanceId=instance.Id,AuthorityEpoch=1,Status=Arty.Application.ProviderOperations.OrganizationAuthorityStatuses.Stable,EstablishedAtUtc=DateTime.UtcNow,UpdatedAtUtc=DateTime.UtcNow});
        f.Db.OrganizationStorageBindings.Add(new(){Id=bindingId,OrganizationId=f.Target,RegistrationIdempotencyKey=Guid.NewGuid(),ValidationIdempotencyKey=Guid.NewGuid(),BindingKey="byos",BindingKind=OrganizationStorageBindingKinds.BringYourOwn,ProviderKind=ArtifactStorageProviderKinds.RemoteAdapter,AdapterBaseUri="https://adapter.example/",CredentialReference="secretref:client:storage-adapter",AllowedObjectHostsJson="[\"storage.example\"]",RootPrefix="client/evidence",State=OrganizationStorageBindingStates.Validated,CreatedByUserId=f.Current.UserId,ActorOrganizationId=f.Target,AccessPath=AccessPath.DirectMember.ToString(),ValidatedAtUtc=DateTime.UtcNow});await f.Db.SaveChangesAsync();
        var before=(await f.Db.OrganizationStorageBindings.SingleAsync()).ConcurrencyToken;var deployed=await f.Service.DeployAsync(f.Target,new(false,false,true),default);
        var command=Assert.Single(f.ProductionControlPlane.Deployments);Assert.Equal(bindingId,command.Storage!.BindingId);Assert.Equal(OrganizationStorageBindingKinds.BringYourOwn,command.Storage.BindingKind);
        var after=await f.Db.OrganizationStorageBindings.SingleAsync();Assert.Equal(before,after.ConcurrencyToken);Assert.DoesNotContain(await f.Db.OrganizationStorageBindingEvents.ToArrayAsync(),item=>item.EventType=="HostedProductionProviderInstalled");Assert.Equal("Initializing",deployed.State);
    }
    [Fact]
    public async Task Production_profile_blocks_malformed_byos_object_host_boundary()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();ConfigureProduction(f,"Commercial");ConfigureEvidenceStorage(f);f.InfrastructureOptions.Production.EvidenceStorage.HostedAdapterBaseUri=string.Empty;f.InfrastructureOptions.Production.EvidenceStorage.HostedAdapterCredentialReference=string.Empty;f.InfrastructureOptions.Production.EvidenceStorage.HostedAllowedObjectHosts=[];
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.com/{directory:D}/v2.0"});
        var instance=new OrganizationDataInstance{Id=Guid.NewGuid(),OrganizationId=f.Target,HostingModel=Arty.Application.ProviderOperations.OrganizationDataHostingModels.OrganizationManaged,Purpose=Arty.Application.ProviderOperations.OrganizationDataInstancePurposes.Working,LifecycleState=Arty.Application.ProviderOperations.OrganizationDataInstanceLifecycleStates.Ready,ServerHost="byos-db.example",DatabaseName="tenant_byos",StorageBindingKey="byos"};
        f.Db.OrganizationDataInstances.Add(instance);f.Db.OrganizationAuthorityStates.Add(new(){OrganizationId=f.Target,CurrentInstanceId=instance.Id,AuthorityEpoch=1,Status=Arty.Application.ProviderOperations.OrganizationAuthorityStatuses.Stable,EstablishedAtUtc=DateTime.UtcNow,UpdatedAtUtc=DateTime.UtcNow});
        f.Db.OrganizationStorageBindings.Add(new(){Id=Guid.NewGuid(),OrganizationId=f.Target,RegistrationIdempotencyKey=Guid.NewGuid(),ValidationIdempotencyKey=Guid.NewGuid(),BindingKey="byos",BindingKind=OrganizationStorageBindingKinds.BringYourOwn,ProviderKind=ArtifactStorageProviderKinds.RemoteAdapter,AdapterBaseUri="https://adapter.example/",CredentialReference="secretref:client:storage-adapter",AllowedObjectHostsJson="not-json",RootPrefix="client/evidence",State=OrganizationStorageBindingStates.Validated,CreatedByUserId=f.Current.UserId,ActorOrganizationId=f.Target,AccessPath=AccessPath.DirectMember.ToString(),ValidatedAtUtc=DateTime.UtcNow});await f.Db.SaveChangesAsync();
        var plan=await f.Service.PlanAsync(f.Target,new(false,false,true),default);
        Assert.False(plan.CanDeploy);Assert.Contains(plan.Requirements,item=>item.Name=="ARTY evidence storage"&&item.State=="BLOCKED");Assert.Empty(f.ProductionControlPlane.Deployments);
    }
    [Fact]
    public async Task Production_profile_rechecks_data_authority_after_storage_control_plane_wait()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();ConfigureProduction(f,"Commercial");ConfigureEvidenceStorage(f);
        f.Db.TenantDatabases.Add(new(){OrganizationId=f.Target,DatabaseName=TenantDatabaseConventions.GetDatabaseName(f.Target),ServerHost="localhost",ProvisioningStatus=TenantProvisioningStatuses.Provisioned});
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.com/{directory:D}/v2.0"});await f.Db.SaveChangesAsync();
        f.ProductionControlPlane.OnDeploy=async _=>{var state=await f.Db.OrganizationAuthorityStates.SingleAsync();state.AuthorityEpoch++;state.UpdatedAtUtc=DateTime.UtcNow;await f.Db.SaveChangesAsync();};
        var error=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.DeployAsync(f.Target,new(false,false,true),default));Assert.Equal(409,error.StatusCode);
        var binding=await f.Db.OrganizationStorageBindings.SingleAsync();Assert.Equal(ArtifactStorageProviderKinds.Disabled,binding.ProviderKind);Assert.DoesNotContain(await f.Db.OrganizationStorageBindingEvents.ToArrayAsync(),item=>item.EventType=="HostedProductionProviderInstalled");
    }    [Fact]
    public async Task Production_control_plane_rejects_storage_receipt_with_wrong_binding_hash()
    {
        var production=ProductionOptions("Commercial");production.EvidenceStorage=EvidenceOptions();var options=new ArtimationInfrastructureOptions{DeploymentProfile="ProductionControlPlane",Production=production};
        var storage=new ArtimationProductionStorageCommand(Guid.NewGuid(),Guid.NewGuid(),1,"default",OrganizationStorageBindingKinds.Hosted,ArtifactStorageProviderKinds.RemoteAdapter,"https://adapter.example/","secretref:arty:production-storage-adapter",new[]{"storage.example"},"organizations/target",Guid.NewGuid().ToString("D"),"/subscriptions/test/resourceGroups/arty/providers/Microsoft.Storage/storageAccounts/arty","https://storage.example/evidence","https://api.loganalytics.azure.com/","policyref:immutable-backup");
        var command=new ArtimationProductionInfrastructureCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"Commercial","approved-region",false,false,0,0,true,"1.2.3",new string('a',64),"https://api.example/",storage);
        var handler=new CallbackHandler(request=>{var hash=Assert.Single(request.Headers.GetValues("X-Arty-Request-Sha256"));return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new ArtimationProductionInfrastructureResult(command.TargetOrganizationId,command.DeploymentId,"Initializing",hash,new string('b',64),true,true,false,new string('c',64),true,true,true))});});
        var adapter=new ArtimationProductionInfrastructureControlPlane(Options.Create(options),new SingleClientFactory(handler),new StaticTokenProvider());var error=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>adapter.DeployAsync(command,default));Assert.Equal("artimation.deployment.production_receipt_invalid",error.Code);
    }
    [Fact]
    public async Task Production_control_plane_requires_challenge_bound_storage_recovery_receipt()
    {
        var production=ProductionOptions("Commercial");production.EvidenceStorage=EvidenceOptions();var options=new ArtimationInfrastructureOptions{DeploymentProfile="ProductionControlPlane",Production=production};
        var storage=StorageCommand();var command=new ArtimationProductionInfrastructureCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"Commercial","approved-region",false,false,0,0,true,"1.2.3",new string('a',64),"https://api.example/",storage,new string('d',64));
        var handler=new CallbackHandler(request=>{var hash=Assert.Single(request.Headers.GetValues("X-Arty-Request-Sha256"));return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new ArtimationProductionInfrastructureResult(command.TargetOrganizationId,command.DeploymentId,"Active",hash,new string('b',64),true,true,true,ArtimationProductionInfrastructureControlPlane.StorageSha256(storage),true,true,true))});});
        var adapter=new ArtimationProductionInfrastructureControlPlane(Options.Create(options),new SingleClientFactory(handler),new StaticTokenProvider());var error=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>adapter.VerifyAsync(command,default));Assert.Equal("artimation.deployment.production_receipt_invalid",error.Code);
    }
    [Fact]
    public async Task Production_control_plane_accepts_fresh_recovery_and_audit_reconstruction_receipt()
    {
        var production=ProductionOptions("Commercial");production.EvidenceStorage=EvidenceOptions();var options=new ArtimationInfrastructureOptions{DeploymentProfile="ProductionControlPlane",Production=production};
        var storage=StorageCommand();var command=new ArtimationProductionInfrastructureCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"Commercial","approved-region",false,false,0,0,true,"1.2.3",new string('a',64),"https://api.example/",storage,new string('d',64));var recovery=Recovery(command);
        var handler=new CallbackHandler(request=>{var hash=Assert.Single(request.Headers.GetValues("X-Arty-Request-Sha256"));return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(new ArtimationProductionInfrastructureResult(command.TargetOrganizationId,command.DeploymentId,"Active",hash,new string('b',64),true,true,true,ArtimationProductionInfrastructureControlPlane.StorageSha256(storage),true,true,true,recovery))});});
        var adapter=new ArtimationProductionInfrastructureControlPlane(Options.Create(options),new SingleClientFactory(handler),new StaticTokenProvider());var result=await adapter.VerifyAsync(command,default);Assert.Equal(recovery.RecoveryDrillId,result.Recovery!.RecoveryDrillId);
    }
    [Fact]
    public async Task Production_control_plane_rejects_verification_challenge_on_deploy_request()
    {
        var options=new ArtimationInfrastructureOptions{DeploymentProfile="ProductionControlPlane",Production=ProductionOptions("Commercial")};
        var command=new ArtimationProductionInfrastructureCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"Commercial","approved-region",true,false,2,0,false,"1.2.3",new string('a',64),"https://api.example/",null,new string('d',64));
        var handler=new CallbackHandler(_=>throw new InvalidOperationException("Invalid deployment request reached the HTTP adapter."));var adapter=new ArtimationProductionInfrastructureControlPlane(Options.Create(options),new SingleClientFactory(handler),new StaticTokenProvider());
        var error=await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>adapter.DeployAsync(command,default));Assert.Equal("artimation.deployment.production_request_invalid",error.Code);
    }
    [Fact]
    public async Task Production_profile_rechecks_authority_after_control_plane_and_fails_closed()
    {
        await using var f=new Fixture();var directory=Guid.NewGuid();ConfigureProduction(f,"Commercial");
        f.Db.OrganizationIdentityProviders.Add(new(){OrganizationId=f.Target,ProviderType=IdentityProviderType.MicrosoftEntra,IsEnabled=true,ExternalTenantId=directory.ToString("D"),Issuer=$"https://login.microsoftonline.com/{directory:D}/v2.0"});await f.Db.SaveChangesAsync();
        f.ProductionControlPlane.OnDeploy=_=>{f.Security.Current=f.Current with{Permissions=new HashSet<string>()};return Task.CompletedTask;};
        Assert.Equal(409,(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>f.Service.DeployAsync(f.Target,new(true,false,false),default))).StatusCode);
        Assert.Single(f.ProductionControlPlane.Deployments);Assert.DoesNotContain(await f.Db.SecurityAuditEvents.ToArrayAsync(),item=>item.EventType=="artimation.infrastructure.production_requested");
    }
    [Theory]
    [InlineData("https://control.example/","api://00000000-0000-0000-0000-000000000001/.default",true)]
    [InlineData("http://control.example/","api://00000000-0000-0000-0000-000000000001/.default",false)]
    [InlineData("https://control.example/","api://00000000-0000-0000-0000-000000000001",false)]
    [InlineData("https://user@control.example/","api://00000000-0000-0000-0000-000000000001/.default",false)]
    public void Production_profile_requires_fixed_https_managed_identity_and_immutable_release(string controlPlane,string scope,bool expected)
    {
        var options=ProductionOptions("Commercial");options.ControlPlaneBaseUri=controlPlane;options.ManagedIdentityScope=scope;Assert.Equal(expected,options.IsValid());
    }
    private static void ConfigureProduction(Fixture fixture,string cloud)
    {
        fixture.InfrastructureOptions.DeploymentProfile="ProductionControlPlane";fixture.InfrastructureOptions.BrowserRunnerInstances=2;fixture.InfrastructureOptions.PowerShellRunnerInstances=1;fixture.InfrastructureOptions.Production=ProductionOptions(cloud);
    }
    private static ArtimationProductionInfrastructureOptions ProductionOptions(string cloud)=>new(){Enabled=true,ControlPlaneBaseUri="https://control.example/",ManagedIdentityScope="api://00000000-0000-0000-0000-000000000001/.default",CloudEnvironment=cloud,Region="approved-region",ReleaseVersion="1.2.3",ReleaseSha256=new string('a',64),ApiBaseUri="https://api.example/"};
    private static void ConfigureEvidenceStorage(Fixture fixture)
    {
        fixture.InfrastructureOptions.Production.EvidenceStorage=EvidenceOptions();fixture.DefenderOptions.Enabled=true;fixture.DefenderOptions.WorkspaceId=Guid.NewGuid().ToString("D");fixture.DefenderOptions.StorageResourceId="/subscriptions/test/resourceGroups/arty/providers/Microsoft.Storage/storageAccounts/arty";fixture.DefenderOptions.BlobContainerUri="https://storage.example/evidence";fixture.DefenderOptions.AllowedBlobHosts=["storage.example"];
    }
    private static ArtimationProductionEvidenceStorageOptions EvidenceOptions()=>new(){Enabled=true,HostedAdapterBaseUri="https://adapter.example/",HostedAdapterCredentialReference="secretref:arty:production-storage-adapter",HostedAllowedObjectHosts=["storage.example"],HostedRootPrefix="organizations",BackupPolicyReference="policyref:immutable-backup"};
    private static ArtimationProductionStorageCommand StorageCommand()=>new(Guid.NewGuid(),Guid.NewGuid(),1,"default",OrganizationStorageBindingKinds.Hosted,ArtifactStorageProviderKinds.RemoteAdapter,"https://adapter.example/","secretref:arty:production-storage-adapter",new[]{"storage.example"},"organizations/target",Guid.NewGuid().ToString("D"),"/subscriptions/test/resourceGroups/arty/providers/Microsoft.Storage/storageAccounts/arty","https://storage.example/evidence","https://api.loganalytics.azure.com/","policyref:immutable-backup");
    private static ArtimationProductionRecoveryReceipt Recovery(ArtimationProductionInfrastructureCommand command)=>new(Guid.NewGuid(),command.VerificationChallenge!,command.Storage!.BackupPolicyReference,command.Storage.DataAuthorityInstanceId,command.Storage.DataAuthorityEpoch,new string('1',64),new string('2',64),new string('3',64),new string('4',64),3,2,4,true,true,DateTimeOffset.UtcNow);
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
        public Microsoft.Extensions.Configuration.IConfigurationRoot Configuration{get;} public ArtimationInfrastructureOptions InfrastructureOptions{get;}=new(); public DefenderForStorageMalwareScannerOptions DefenderOptions{get;}=new(); public FakeProductionControlPlane ProductionControlPlane{get;}=new(); public FakeTenantFactory TenantFactory{get;}=new();
        public ActiveSecurityContext Current{get;}public CurrentSecurity Security{get;}public ArtimationInfrastructureDeploymentService Service{get;}
        public Fixture()
        {
            Current=new(Guid.NewGuid(),Target,Target,null,AccessPath.DirectMember,null,null,new HashSet<string>{ArtyPermissions.Artimation.Runner.Admin,ArtyPermissions.Deployment.View,ArtyPermissions.Deployment.Manage,ArtyPermissions.Storage.Manage});Security=new(){Current=Current};
            var config=new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Arty:Deployment:AllowedStorageAdapterHosts","adapter.example"}}).Build();Configuration=config;var authority=new OrganizationDataAuthorityResolver(Db);var storage=new OrganizationStorageBindingResolver(Db,authority);
            var host=new TestHost();var managed=Options.Create(new ArtyManagedStorageOptions());var backend=new ArtyManagedArtifactObjectStorageBackend(managed,new EphemeralDataProtectionProvider(),TimeProvider.System,host);
            InfrastructureOptions.StateDirectory=StateDirectory; Service=new(Db,TenantFactory,Security,authority,storage,Options.Create(InfrastructureOptions),managed,host,config,new OptionsCache<JwtBearerOptions>(),new OptionsCache<ArtimationRunnerAuthenticationOptions>(),backend,ProductionControlPlane,Options.Create(DefenderOptions),new DeploymentRuntimeProfile(config));
        }
        public ValueTask DisposeAsync()=>Db.DisposeAsync();
    }
    private sealed class StaticTokenProvider:IArtimationProductionControlPlaneTokenProvider
    {public Task<AccessToken> GetAsync(ArtimationProductionInfrastructureOptions options,CancellationToken cancellationToken)=>Task.FromResult(new AccessToken("test-token",DateTimeOffset.UtcNow.AddMinutes(5)));}
    private sealed class SingleClientFactory(HttpMessageHandler handler):IHttpClientFactory
    {private readonly HttpClient client=new(handler,false);public HttpClient CreateClient(string name)=>client;}
    private sealed class CallbackHandler(Func<HttpRequestMessage,Task<HttpResponseMessage>> callback):HttpMessageHandler
    {protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)=>callback(request);}    private sealed class FakeTenantFactory:IArtimationInfrastructureTenantContextFactory
    {
        private readonly string name="infra-tenant-"+Guid.NewGuid().ToString("N");
        public Task<TenantDbContext> CreateAsync(Guid targetOrganizationId,CancellationToken cancellationToken)=>Task.FromResult(new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(name).Options));
    }    private sealed class FakeProductionControlPlane:IArtimationProductionInfrastructureControlPlane
    {
        public ArtimationInfrastructureRequirement Readiness { get; set; } = new("Production control plane", "READY", "Configured test control plane");
        public List<ArtimationProductionInfrastructureCommand> Deployments { get; } = [];
        public List<ArtimationProductionInfrastructureCommand> Verifications { get; } = [];
        public Func<ArtimationProductionInfrastructureCommand,Task>? OnDeploy { get; set; }
        public async Task<ArtimationProductionInfrastructureResult> DeployAsync(ArtimationProductionInfrastructureCommand command,CancellationToken cancellationToken)
        {
            Deployments.Add(command); if(OnDeploy is not null)await OnDeploy(command); return Result(command,"Initializing",false);
        }
        public Task<ArtimationProductionInfrastructureResult> VerifyAsync(ArtimationProductionInfrastructureCommand command,CancellationToken cancellationToken)
        {Verifications.Add(command);return Task.FromResult(Result(command,"Active",true));}
        private static ArtimationProductionInfrastructureResult Result(ArtimationProductionInfrastructureCommand command,string state,bool verified)
        {
            var bytes=JsonSerializer.SerializeToUtf8Bytes(command,new JsonSerializerOptions(JsonSerializerDefaults.Web));var hash=Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes));
            var storageHash=command.Storage is null?null:ArtimationProductionInfrastructureControlPlane.StorageSha256(command.Storage);
            var recovery=verified&&command.Storage is not null?Recovery(command):null;
            return new(command.TargetOrganizationId,command.DeploymentId,state,hash,new string('e',64),true,true,verified,storageHash,command.Storage is not null,command.Storage is not null,command.Storage is not null,recovery);
        }
    }    private sealed class CurrentSecurity:ICurrentSecurityContext
    {public ActiveSecurityContext? Current{get;set;}public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken ct=default)=>Task.FromResult(Current);}
    private sealed class TestHost:IHostEnvironment
    {public string EnvironmentName{get;set;}=Environments.Production;public string ApplicationName{get;set;}="Test";public string ContentRootPath{get;set;}=AppContext.BaseDirectory;public IFileProvider ContentRootFileProvider{get;set;}=new NullFileProvider();}
}
