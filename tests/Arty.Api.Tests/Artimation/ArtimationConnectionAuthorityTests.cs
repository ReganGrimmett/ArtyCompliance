using System.Text.Json;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationConnectionAuthorityTests
{
    [Fact]
    public void Production_registration_uses_one_live_source_authority_for_execution_and_admission()
    {
        using var factory = new WebApplicationFactory<Program>();
        _ = factory.CreateClient();
        var authority = factory.Services.GetRequiredService<ArtimationConnectionExecutionAuthority>();
        Assert.Same(authority, factory.Services.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionExecutionAuthority>());
        Assert.Same(authority, factory.Services.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationConnectionSourceAdmissionAuthority>());
        Assert.IsType<ArtimationConnectionTenantServiceFactory>(factory.Services.GetRequiredService<IArtimationConnectionTenantServiceFactory>());
        using var scope = factory.Services.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationJobTenantService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationDispatcherTenantService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationInvocationJournalTenantService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationWorkflowExecutionTenantService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationPowerShellRuntimeBinder>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<Arty.Api.Data.Tenant.Artimation.ArtimationScriptTestRunTenantService>());
    }

    [Fact]
    public void Authorized_Provider_keeps_distinct_Actor_Target_and_exact_grant()
    {
        var current = Context() with { ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ProviderDelegated,
            AccessGrantId = Guid.NewGuid() };
        var actor = ArtimationConnectionAuthority.Require(current, current.TargetOrganizationId, P.Connection.Publish, P.Connection.Activate);
        Assert.Equal(current.UserId, actor.UserId);
        Assert.Equal(current.ActorOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
        Assert.Equal(current.AccessGrantId, actor.AccessGrantId);
        Assert.NotEqual(actor.ActorOrganizationId, actor.TargetOrganizationId);
    }

    [Theory]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("user")]
    [InlineData("assessment")]
    [InlineData("external")]
    [InlineData("direct-grant")]
    [InlineData("empty-grant")]
    [InlineData("legacy")]
    [InlineData("no-prerequisite")]
    [InlineData("no-activate")]
    [InlineData("no-publish")]
    [InlineData("wildcard")]
    public void Unsafe_context_or_incomplete_publish_authority_is_denied(string mutation)
    {
        var current = Context();
        var target = current.TargetOrganizationId;
        current = mutation switch
        {
            "target" => current with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => current with { ActorOrganizationId = Guid.NewGuid() },
            "user" => current with { UserId = Guid.Empty },
            "assessment" => current with { AssessmentId = Guid.NewGuid() },
            "external" => current with { AccessPath = AccessPath.ExternalGrant, AccessGrantId = Guid.NewGuid() },
            "direct-grant" => current with { AccessGrantId = Guid.NewGuid() },
            "empty-grant" => current with { ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ProviderDelegated, AccessGrantId = Guid.Empty },
            "legacy" => current with { Permissions = new HashSet<string> { P.View, P.Manage } },
            "no-prerequisite" => current with { Permissions = new HashSet<string> { P.Connection.Publish, P.Connection.Activate } },
            "no-activate" => current with { Permissions = new HashSet<string> { P.Connection.View, P.Connection.Publish } },
            "no-publish" => current with { Permissions = new HashSet<string> { P.Connection.View, P.Connection.Activate } },
            "wildcard" => current with { Permissions = new HashSet<string> { "*", "artimation.*", "artimation.connection.*" } },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationConnectionAuthority.Require(current, target, P.Connection.Publish, P.Connection.Activate));
    }

    [Theory]
    [InlineData(P.Connection.Create)]
    [InlineData(P.Connection.Validate)]
    [InlineData(P.Connection.Publish)]
    [InlineData(P.Connection.Activate)]
    [InlineData(P.Connection.Disable)]
    [InlineData(P.Connection.Retire)]
    public void Each_sensitive_capability_requires_its_own_grant_and_view(string permission)
    {
        var current = Context() with { Permissions = new HashSet<string> { P.Connection.View } };
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationConnectionAuthority.Require(current, current.TargetOrganizationId, permission));
        Assert.False(ArtimationPermissionCatalog.IsGranted(new[] { permission }, permission));
        current = current with { Permissions = new HashSet<string> { P.Connection.View, permission } };
        _ = ArtimationConnectionAuthority.Require(current, current.TargetOrganizationId, permission);
        Assert.DoesNotContain(P.Runner.Admin, ArtimationPermissionCatalog.FindBundle("connection-admin")!.Permissions);
    }

    [Theory]
    [InlineData("GET", "", P.Connection.View, false)]
    [InlineData("GET", "/{connectionId:guid}", P.Connection.View, false)]
    [InlineData("GET", "/{connectionId:guid}/versions", P.Connection.View, false)]
    [InlineData("GET", "/{connectionId:guid}/versions/{versionId:guid}", P.Connection.View, false)]
    [InlineData("POST", "", P.Connection.Create, false)]
    [InlineData("POST", "/{connectionId:guid}/validate", P.Connection.Validate, false)]
    [InlineData("POST", "/{connectionId:guid}/versions", P.Connection.Publish, true)]
    [InlineData("POST", "/{connectionId:guid}/activate", P.Connection.Activate, false)]
    [InlineData("POST", "/{connectionId:guid}/disable", P.Connection.Disable, false)]
    [InlineData("POST", "/{connectionId:guid}/retire", P.Connection.Retire, false)]
    [InlineData("GET", "/sources", P.Connection.View, false)]
    [InlineData("POST", "/{connectionId:guid}/validate-source", P.Connection.Validate, false)]
    [InlineData("POST", "/{connectionId:guid}/versions/from-source", P.Connection.Publish, true)]
    public void Management_routes_enforce_explicit_granular_capabilities(string method, string suffix, string permission, bool activation)
    {
        using var factory = new WebApplicationFactory<Program>();
        _ = factory.CreateClient();
        var route = "/api/organizations/{organizationId:guid}/artimation/connections" + suffix;
        var endpoint = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Single(candidate => candidate.RoutePattern.RawText?.TrimEnd('/') == route &&
                candidate.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
        var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(value => value.Policy).ToArray();
        Assert.Contains(permission, policies);
        if (activation) Assert.Contains(P.Connection.Activate, policies);
        Assert.DoesNotContain(P.Manage, policies);
    }

    [Theory]
    [InlineData("credentialReference")]
    [InlineData("actorOrganizationId")]
    [InlineData("targetOrganizationId")]
    [InlineData("sourceConnectionVersionId")]
    public void Public_configuration_does_not_accept_caller_credential_or_authority_fields(string field)
    {
        var json = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["cloudEnvironment"] = "Commercial", [field] = "untrusted-value"
        });
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationConnectionEndpoints.ConfigurationRequest>(
            json, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Fact]
    public void Configuration_request_omits_credential_authority_and_other_capabilities_cannot_authorize_management()
    {
        var request = JsonSerializer.Deserialize<ArtimationConnectionEndpoints.ConfigurationRequest>(
            """{"cloudEnvironment":"Commercial","approvedHosts":["portal.example.test"]}""",
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Null(request.ToDraft().CredentialReference);
        Assert.Equal(ArtimationAuthenticationModes.None, request.ToDraft().AuthenticationMode);
        var current = Context();
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationConnectionAuthority.Require(current, current.TargetOrganizationId, P.Automation.View));
    }

    private static ActiveSecurityContext Context()
    {
        var target = Guid.NewGuid();
        return new(Guid.NewGuid(), target, target, null, AccessPath.DirectMember, null, null,
            new HashSet<string> { P.Connection.View, P.Connection.Create, P.Connection.Validate, P.Connection.Publish,
                P.Connection.Activate, P.Connection.Disable, P.Connection.Retire, P.Automation.View });
    }
}
