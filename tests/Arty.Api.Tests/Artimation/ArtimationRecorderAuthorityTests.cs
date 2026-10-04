using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRecorderAuthorityTests
{
    [Fact]
    public void Direct_owner_with_edit_and_test_can_record_but_view_alone_cannot()
    {
        var context = Context();
        var actor = ArtimationRecorderAuthority.RequireOwner(context, context.TargetOrganizationId, P.Automation.Edit, true);
        Assert.Equal(context.UserId, actor.UserId);
        Assert.Equal(context.TargetOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(actor.ActorOrganizationId, actor.TargetOrganizationId);
        var viewer = context with { Permissions = new HashSet<string> { P.Automation.View } };
        _ = ArtimationRecorderAuthority.RequireOwner(viewer, viewer.TargetOrganizationId, P.Automation.View, false);
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRecorderAuthority.RequireOwner(viewer, viewer.TargetOrganizationId, P.Automation.Edit, true));
    }

    [Theory]
    [InlineData("no-edit")]
    [InlineData("no-test")]
    [InlineData("no-prerequisite")]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("provider")]
    [InlineData("external")]
    [InlineData("grant")]
    [InlineData("user")]
    public void Incomplete_permission_or_foreign_context_is_denied(string mutation)
    {
        var context = Context();
        context = mutation switch
        {
            "no-edit" => context with { Permissions = new HashSet<string> { P.Automation.View, P.Validation.Test } },
            "no-test" => context with { Permissions = new HashSet<string> { P.Automation.View, P.Automation.Edit } },
            "no-prerequisite" => context with { Permissions = new HashSet<string> { P.Automation.Edit, P.Validation.Test } },
            "target" => context with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => context with { ActorOrganizationId = Guid.NewGuid() },
            "provider" => context with { AccessPath = AccessPath.ProviderDelegated },
            "external" => context with { AccessPath = AccessPath.ExternalGrant },
            "grant" => context with { AccessGrantId = Guid.NewGuid() },
            "user" => context with { UserId = Guid.Empty },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRecorderAuthority.RequireOwner(context, context.TargetOrganizationId, P.Automation.Edit, true));
    }

    [Fact]
    public void Cancellation_remains_available_when_test_permission_is_revoked()
    {
        var context = Context() with { Permissions = new HashSet<string> { P.Automation.View, P.Automation.Edit } };
        _ = ArtimationRecorderAuthority.RequireOwner(context, context.TargetOrganizationId, P.Automation.Edit, false);
    }

    [Theory]
    [InlineData("POST", "", P.Automation.Edit, true)]
    [InlineData("GET", "/{sessionId:guid}", P.Automation.View, false)]
    [InlineData("POST", "/{sessionId:guid}/actions", P.Automation.Edit, true)]
    [InlineData("POST", "/{sessionId:guid}/complete", P.Automation.Edit, true)]
    [InlineData("POST", "/{sessionId:guid}/cancel", P.Automation.Edit, false)]
    public void Recorder_routes_require_granular_permissions(string method, string suffix, string permission, bool test)
    {
        using var factory = new WebApplicationFactory<Program>();
        _ = factory.CreateClient();
        var route = "/api/organizations/{organizationId:guid}/artimation/recipes/{recipeDefinitionId:guid}/recordings" + suffix;
        var endpoint = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Single(candidate => candidate.RoutePattern.RawText?.TrimEnd('/') == route &&
                candidate.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
        var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(value => value.Policy).ToArray();
        Assert.Contains(permission, policies);
        Assert.Equal(test, policies.Contains(P.Validation.Test));
    }

    private static ActiveSecurityContext Context()
    {
        var owner = Guid.NewGuid();
        return new(Guid.NewGuid(), owner, owner, null, AccessPath.DirectMember, null, null,
            new HashSet<string> { P.Automation.View, P.Automation.Edit, P.Validation.Test });
    }
}