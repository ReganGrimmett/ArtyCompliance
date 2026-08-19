using Arty.Api.Services.Authentication;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Arty.Api.Tests;

public sealed class AuthenticationSchemeRoutingTests
{
    [Fact]
    public void EntraRoot_UsesEntraBearer()
    {
        var context =
            CreateContext(
                "/api/auth/entra");

        Assert.Equal(
            AuthenticationSchemeRouting
                .EntraBearer,
            AuthenticationSchemeRouting
                .Select(context));
    }

    [Fact]
    public void EntraWorkspaceEndpoint_UsesEntraBearer()
    {
        var context =
            CreateContext(
                "/api/auth/entra/workspaces");

        Assert.Equal(
            AuthenticationSchemeRouting
                .EntraBearer,
            AuthenticationSchemeRouting
                .Select(context));
    }

    [Fact]
    public void SimilarPath_FailsClosedToArtyBearer()
    {
        var context =
            CreateContext(
                "/api/auth/entra-invalid");

        Assert.Equal(
            AuthenticationSchemeRouting
                .ArtyContextBearer,
            AuthenticationSchemeRouting
                .Select(context));
    }

    [Fact]
    public void TenantEndpoint_UsesArtyContextBearer()
    {
        var context =
            CreateContext(
                "/api/organizations/example/frameworks");

        Assert.Equal(
            AuthenticationSchemeRouting
                .ArtyContextBearer,
            AuthenticationSchemeRouting
                .Select(context));
    }

    private static DefaultHttpContext
        CreateContext(
            string path)
    {
        var context =
            new DefaultHttpContext();

        context.Request.Path =
            path;

        return context;
    }
}
