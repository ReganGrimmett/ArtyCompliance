using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationMicrosoftBrowserConnectionTests
{
    [Fact]
    public async Task Validate_is_readonly_and_publish_preserves_graph_credentials_and_immutable_directory_authority()
    {
        await using var f=await ArtimationApprovedSourceFixture.CreateAsync();var service=Service(f);
        var connection=await f.Connections().CreateAsync(new(f.Target,"microsoft-browser",ArtimationMicrosoftDirectoryMetadata.ServiceType,f.ProviderActor));
        var versions=await f.Db.ArtimationConnectionVersions.CountAsync();var audits=await f.Db.ArtimationAuditEvents.CountAsync();
        var validation=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.ProviderActor);
        Assert.True(validation.ConfigurationValid);Assert.Equal("HumanAuthenticationRequired",validation.ConnectivityStatus);
        Assert.Equal(versions,await f.Db.ArtimationConnectionVersions.CountAsync());Assert.Equal(audits,await f.Db.ArtimationAuditEvents.CountAsync());
        var version=await service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,validation.Fingerprint,f.ProviderActor);
        Assert.Equal("Interactive",version.AuthenticationMode);Assert.Equal(validation.Fingerprint,version.Fingerprint);
        await using var restarted=f.Open();var state=await f.Authority.RequireAsync(restarted,f.Target,connection.Id,version.ConnectionVersionId,version.Fingerprint);
        Assert.Null(state.Draft.CredentialReference);Assert.Null(state.SourceAdmission);Assert.Equal(f.DirectoryTenant,state.MicrosoftDirectory!.DirectoryTenantId);
        Assert.Equal(f.IdentityProvider,state.MicrosoftDirectory.IdentityProviderId);Assert.Equal(f.Target,state.MicrosoftDirectory.TargetOrganizationId);
        Assert.Equal(ArtimationMicrosoftDirectoryMetadata.ApprovedHosts.Count,state.Descriptor.ApprovedHosts.Count);
        var graph=await f.Authority.RequireAsync(restarted,f.Target,f.Anchor.Id,f.AnchorVersion.ConnectionVersionId,f.AnchorVersion.Fingerprint);
        Assert.Equal(ArtimationApprovedSourceFixture.Credential,graph.Draft.CredentialReference);Assert.DoesNotContain(ArtimationApprovedSourceFixture.Credential,JsonSerializer.Serialize(version));
        var audit=await restarted.ArtimationAuditEvents.SingleAsync(x=>x.ConnectionId==connection.Id && x.EventType=="artimation.connection.microsoft_directory_admitted");
        Assert.Equal(f.ProviderActor.ActorOrganizationId,audit.ActorOrganizationId);Assert.Equal(f.Target,audit.TargetOrganizationId);
    }
    [Theory]
    [InlineData("idp-disabled")][InlineData("idp-issuer")][InlineData("idp-tenant")][InlineData("organization-disabled")]
    public async Task Revoked_directory_cannot_publish_with_a_previous_validation_receipt(string change)
    {
        await using var f=await ArtimationApprovedSourceFixture.CreateAsync();var service=Service(f);
        var connection=await f.Connections().CreateAsync(new(f.Target,"microsoft-browser",ArtimationMicrosoftDirectoryMetadata.ServiceType,f.Actor));
        var validation=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.Actor);var versions=await f.Db.ArtimationConnectionVersions.CountAsync();var audits=await f.Db.ArtimationAuditEvents.CountAsync();
        await f.RevokeAsync(change);
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,validation.Fingerprint,f.Actor));
        Assert.Equal(versions,await f.Db.ArtimationConnectionVersions.CountAsync());Assert.Equal(audits,await f.Db.ArtimationAuditEvents.CountAsync());
    }
    [Theory]
    [InlineData("idp-disabled")][InlineData("idp-issuer")][InlineData("idp-tenant")][InlineData("organization-disabled")]
    public async Task Runtime_and_reactivation_fail_closed_after_source_revocation_but_history_remains_readable(string change)
    {
        await using var f=await ArtimationApprovedSourceFixture.CreateAsync();var service=Service(f);
        var connection=await f.Connections().CreateAsync(new(f.Target,"microsoft-browser",ArtimationMicrosoftDirectoryMetadata.ServiceType,f.Actor));
        var validation=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.Actor);
        var version=await service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,validation.Fingerprint,f.Actor);
        await f.RevokeAsync(change);await using var restarted=f.Open();
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Authority.RequireAsync(restarted,f.Target,connection.Id,version.ConnectionVersionId,version.Fingerprint));
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Authority.AcquireAsync(restarted,f.Target,connection.Id,version.ConnectionVersionId,version.Fingerprint));
        var current=await f.Connections(restarted).GetAsync(f.Target,connection.Id,f.Actor);
        var disabled=await f.Connections(restarted).ChangeStatusAsync(new(connection.Id,current.ConcurrencyToken,"Disabled",f.Actor));
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Connections(restarted).ChangeStatusAsync(new(connection.Id,disabled.ConcurrencyToken,"Active",f.Actor)));
        Assert.Equal(version.Fingerprint,Assert.Single((await f.Connections(restarted).HistoryAsync(f.Target,connection.Id,f.Actor)).Items).Fingerprint);
        Assert.Equal("Disabled",(await f.Connections(restarted).GetAsync(f.Target,connection.Id,f.Actor)).Status);
    }
    [Fact]
    public async Task Foreign_target_foreign_receipt_and_graph_service_cannot_be_repurposed()
    {
        await using var f=await ArtimationApprovedSourceFixture.CreateAsync();var service=Service(f);
        var connection=await f.Connections().CreateAsync(new(f.Target,"microsoft-browser",ArtimationMicrosoftDirectoryMetadata.ServiceType,f.Actor));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.ValidateAsync(f.Db,f.ForeignTarget,connection.Id,new(f.Actor.UserId,f.ForeignTarget,f.ForeignTarget,"DirectMember",null,null)));
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>service.ValidateAsync(f.Db,f.Target,f.Anchor.Id,f.Actor));
        var validation=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.Actor);
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,new string('b',64),f.Actor));
        Assert.Null((await f.Connections().GetAsync(f.Target,connection.Id,f.Actor)).CurrentPublishedVersionNumber);
        var version=await service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,validation.Fingerprint,f.Actor);
        await using var restarted=f.Open();await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>f.Authority.RequireAsync(restarted,f.ForeignTarget,connection.Id,version.ConnectionVersionId,version.Fingerprint));
    }
    [Fact]
    public async Task Provider_change_after_validation_requires_fresh_validation_before_publication()
    {
        await using var f=await ArtimationApprovedSourceFixture.CreateAsync();var service=Service(f);
        var connection=await f.Connections().CreateAsync(new(f.Target,"microsoft-browser",ArtimationMicrosoftDirectoryMetadata.ServiceType,f.Actor));
        var old=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.Actor);
        await using(var control=f.OpenControl()){var provider=await control.OrganizationIdentityProviders.SingleAsync(x=>x.Id==f.IdentityProvider);provider.UpdatedAtUtc=DateTime.UtcNow;await control.SaveChangesAsync();}
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,old.Fingerprint,f.Actor));
        var current=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.Actor);Assert.NotEqual(old.Fingerprint,current.Fingerprint);
        Assert.Equal(current.Fingerprint,(await service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,current.Fingerprint,f.Actor)).Fingerprint);
    }
    [Theory]
    [InlineData("directoryTenantId")][InlineData("credentialReference")][InlineData("issuer")][InlineData("targetOrganizationId")]
    [InlineData("approvedHosts")][InlineData("sourceId")][InlineData("clientId")][InlineData("token")][InlineData("cookie")]
    public void Public_profile_requests_reject_caller_identity_credentials_and_host_authority(string field)
    {
        var json="{\""+field+"\":\"untrusted\"}";
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<ArtimationConnectionEndpoints.MicrosoftBrowserValidationRequest>(json));
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<ArtimationConnectionEndpoints.MicrosoftBrowserRequest>(json));
    }
    [Fact]
    public async Task Ordinary_public_publication_cannot_forge_directory_metadata_or_interactive_credentials()
    {
        await using var f=await ArtimationApprovedSourceFixture.CreateAsync();var service=Service(f);
        var connection=await f.Connections().CreateAsync(new(f.Target,"microsoft-browser",ArtimationMicrosoftDirectoryMetadata.ServiceType,f.Actor));
        var proof=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.Actor);
        await using var lease=await f.Authority.AcquireDirectoryAsync(f.Db,f.Target,connection.Id);
        var draft=ArtimationMicrosoftBrowserConnectionService.Draft(lease.Admission);
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Connections().PublishPublicVersionAsync(f.Target,new(connection.Id,connection.ConcurrencyToken,draft,f.Actor)));
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>f.Connections().PublishPublicVersionAsync(f.Target,new(connection.Id,connection.ConcurrencyToken,draft with{AuthenticationMode="None"},f.Actor)));
        Assert.True(proof.ConfigurationValid);
    }
    [Fact]
    public async Task Native_binding_is_derived_from_immutable_directory_and_preserves_actor_target_and_parent_deadline()
    {
        await using var f=await ArtimationApprovedSourceFixture.CreateAsync();var service=Service(f);
        var connection=await f.Connections().CreateAsync(new(f.Target,"microsoft-browser",ArtimationMicrosoftDirectoryMetadata.ServiceType,f.ProviderActor));
        var proof=await service.ValidateAsync(f.Db,f.Target,connection.Id,f.ProviderActor);
        var version=await service.PublishAsync(f.Db,f.Target,connection.Id,connection.ConcurrencyToken,proof.Fingerprint,f.ProviderActor);
        var state=await f.Authority.RequireAsync(f.Db,f.Target,connection.Id,version.ConnectionVersionId,version.Fingerprint);
        var deadline=DateTime.UtcNow.AddMinutes(1);var request=new ArtimationNativeActionRequest(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
            f.ProviderActor.ActorOrganizationId,f.Target,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),WebMicrosoftAuthenticationRules.ActionType,1,"{}",30,deadline,
            state.Descriptor.ApprovedHosts,[],[]);
        var bound=ArtimationMicrosoftDirectoryMetadata.Bind(request,state.MicrosoftDirectory!,connection.Id,version.ConnectionVersionId,version.Fingerprint,deadline);
        Assert.Equal(f.DirectoryTenant,bound.MicrosoftAuthentication!.DirectoryTenantId);Assert.Equal(f.ProviderActor.ActorOrganizationId,bound.MicrosoftAuthentication.ActorOrganizationId);
        Assert.Equal(f.Target,bound.MicrosoftAuthentication.TargetOrganizationId);Assert.Equal(deadline,bound.MicrosoftAuthentication.NotAfterUtc);
        Assert.Throws<ArtimationPolicyException>(()=>ArtimationMicrosoftDirectoryMetadata.Bind(request with{TargetOrganizationId=f.ForeignTarget},state.MicrosoftDirectory!,connection.Id,version.ConnectionVersionId,version.Fingerprint,deadline));
    }
    [Fact]
    public async Task New_sign_in_profile_publication_preserves_legacy_schema_authority_and_history()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var connection = await f.Connections().CreateAsync(new(f.Target, "microsoft-browser", ArtimationMicrosoftDirectoryMetadata.ServiceType, f.Actor));
        ArtimationMicrosoftDirectoryAdmission legacy;
        await using (var lease = await f.Authority.AcquireDirectoryAsync(f.Db, f.Target, connection.Id)) legacy = lease.Admission with { SchemaVersion = 1 };
        var old = await f.Connections().PublishVersionAsync(new(connection.Id, connection.ConcurrencyToken, ArtimationMicrosoftBrowserConnectionService.Draft(legacy), f.Actor));
        await using var restarted = f.Open();
        var state = await f.Authority.RequireAsync(restarted, f.Target, connection.Id, old.ConnectionVersionId, old.Fingerprint);
        Assert.Equal(1, state.MicrosoftDirectory!.SchemaVersion); Assert.Equal(12, state.Descriptor.ApprovedHosts.Count);
        await using (var fence = await f.Authority.AcquireAsync(restarted, f.Target, connection.Id, old.ConnectionVersionId, old.Fingerprint)) await fence.CommitAsync(CancellationToken.None);
        var service = Service(f); var current = await f.Connections().GetAsync(f.Target, connection.Id, f.Actor);
        var validation = await service.ValidateAsync(f.Db, f.Target, connection.Id, f.Actor);
        var updated = await service.PublishAsync(f.Db, f.Target, connection.Id, current.ConcurrencyToken, validation.Fingerprint, f.Actor);
        var next = await f.Authority.RequireAsync(restarted, f.Target, connection.Id, updated.ConnectionVersionId, updated.Fingerprint);
        Assert.Equal(3, next.MicrosoftDirectory!.SchemaVersion);
        Assert.Equal(ArtimationMicrosoftDirectoryMetadata.ApprovedHosts.Count, next.Descriptor.ApprovedHosts.Count);
        Assert.Contains(WebMicrosoftAuthenticationRules.SignInManagementHost, next.Descriptor.ApprovedHosts);
        Assert.Equal(old.Fingerprint, (await f.Connections().HistoryAsync(f.Target, connection.Id, f.Actor)).Items.Single(x => x.ConnectionVersionId == old.ConnectionVersionId).Fingerprint);
    }
    [Fact]
    public async Task Historical_frame_profile_remains_readable_after_sign_in_profile_publication()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var connection = await f.Connections().CreateAsync(new(f.Target, "microsoft-browser", ArtimationMicrosoftDirectoryMetadata.ServiceType, f.Actor));
        ArtimationMicrosoftDirectoryAdmission frameProfile;
        await using (var lease = await f.Authority.AcquireDirectoryAsync(f.Db, f.Target, connection.Id))
            frameProfile = lease.Admission with { SchemaVersion = 2 };
        var historical = await f.Connections().PublishVersionAsync(new(connection.Id, connection.ConcurrencyToken,
            ArtimationMicrosoftBrowserConnectionService.Draft(frameProfile), f.Actor));
        var original = await f.Db.ArtimationConnectionVersions.AsNoTracking()
            .SingleAsync(x => x.Id == historical.ConnectionVersionId);
        var service = Service(f); var current = await f.Connections().GetAsync(f.Target, connection.Id, f.Actor);
        var validation = await service.ValidateAsync(f.Db, f.Target, connection.Id, f.Actor);
        var updated = await service.PublishAsync(f.Db, f.Target, connection.Id, current.ConcurrencyToken, validation.Fingerprint, f.Actor);
        await using var restarted = f.Open();
        var currentState = await f.Authority.RequireAsync(restarted, f.Target, connection.Id, updated.ConnectionVersionId, updated.Fingerprint);
        Assert.Equal(3, currentState.MicrosoftDirectory!.SchemaVersion);
        Assert.Contains(WebMicrosoftAuthenticationRules.SignInManagementHost, currentState.Descriptor.ApprovedHosts);
        var preserved = await restarted.ArtimationConnectionVersions.AsNoTracking().Include(x => x.Connection)
            .SingleAsync(x => x.Id == historical.ConnectionVersionId);
        Assert.Equal(original.MetadataJson, preserved.MetadataJson);
        Assert.Equal(original.ApprovedHostsJson, preserved.ApprovedHostsJson);
        Assert.Equal(original.Fingerprint, preserved.Fingerprint);
        var oldAdmission = ArtimationMicrosoftDirectoryMetadata.Read(
            ArtimationConnectionTenantService.ReadVerifiedDraft(preserved.Connection, preserved).MetadataJson);
        Assert.Equal(2, oldAdmission!.SchemaVersion);
        Assert.DoesNotContain(WebMicrosoftAuthenticationRules.SignInManagementHost,
            ArtimationMicrosoftDirectoryMetadata.HostsFor(oldAdmission.SchemaVersion));
    }
    [Theory]
    [InlineData("new-host-on-old")][InlineData("missing-new-host")][InlineData("wildcard")][InlineData("foreign-host")][InlineData("unknown-schema")]
    public async Task Profile_hosts_are_exact_and_schema_bound(string cause)
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var connection = await f.Connections().CreateAsync(new(f.Target, "microsoft-browser", ArtimationMicrosoftDirectoryMetadata.ServiceType, f.Actor));
        await using var lease = await f.Authority.AcquireDirectoryAsync(f.Db, f.Target, connection.Id);
        var admission = lease.Admission; var draft = ArtimationMicrosoftBrowserConnectionService.Draft(admission);
        switch (cause)
        {
            case "new-host-on-old": admission = admission with { SchemaVersion = 1 }; break;
            case "missing-new-host": draft = draft with { ApprovedHosts = draft.ApprovedHosts.Take(12).ToArray() }; break;
            case "wildcard": draft = draft with { ApprovedHosts = draft.ApprovedHosts.Take(draft.ApprovedHosts.Count - 1).Append("*.reactblade.portal.azure.net").ToArray() }; break;
            case "foreign-host": draft = draft with { ApprovedHosts = draft.ApprovedHosts.Take(draft.ApprovedHosts.Count - 1).Append("foreign.example.test").ToArray() }; break;
            default: admission = admission with { SchemaVersion = 4 }; break;
        }
        Assert.Throws<ArtimationPolicyException>(() => ArtimationMicrosoftDirectoryMetadata.RequireDraft(ArtimationMicrosoftDirectoryMetadata.ServiceType, draft, admission));
    }
    private static ArtimationMicrosoftBrowserConnectionService Service(ArtimationApprovedSourceFixture f)=>new(f.Authority,new ArtimationConnectionTenantServiceFactory(f.Authority));
}
