using System.Security.Claims;
using Arty.Api.Authorization;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Arty.Api.Tests.Security;

public sealed class PermissionAuthorizationTests
{
    [Fact]
    public void PermissionCatalog_DefinesRegisteredPermissions()
    {
        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Organization.View));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Assessment.Create));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Artifact.Approve));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Report.Export));

        Assert.False(
            ArtyPermissions.IsDefined(
                "unknown.permission"));

        Assert.False(
            ArtyPermissions.IsDefined(
                null));

        Assert.False(
            ArtyPermissions.IsDefined(
                string.Empty));

        Assert.Equal(
            ArtyPermissions.All.Count,
            ArtyPermissions.All
                .Distinct(
                    StringComparer.Ordinal)
                .Count());
    }

    [Fact]
    public void RequirePermission_UnknownPermission_Throws()
    {
        var builder =
            WebApplication.CreateBuilder();

        var app =
            builder.Build();

        var route =
            app.MapGet(
                "/permission-test",
                () => Results.Ok());

        var exception =
            Assert.Throws<
                InvalidOperationException>(
                    () =>
                        route.RequirePermission(
                            "unknown.permission"));

        Assert.Contains(
            "Unknown Arty permission",
            exception.Message);
    }

    [Fact]
    public async Task KnownPermission_WithLivePermission_Succeeds()
    {
        var securityContext =
            new TestCurrentSecurityContext
            {
                Current =
                    CreateContext(
                        ArtyPermissions.Artifact.View)
            };

        var authorized =
            await AuthorizeAsync(
                securityContext,
                ArtyPermissions.Artifact.View);

        Assert.True(
            authorized);
    }

    [Fact]
    public async Task KnownPermission_WithoutPermission_FailsClosed()
    {
        var securityContext =
            new TestCurrentSecurityContext
            {
                Current =
                    CreateContext(
                        ArtyPermissions.Organization.View)
            };

        var authorized =
            await AuthorizeAsync(
                securityContext,
                ArtyPermissions.Artifact.View);

        Assert.False(
            authorized);
    }

    [Fact]
    public async Task MissingSecurityContext_FailsClosed()
    {
        var securityContext =
            new TestCurrentSecurityContext
            {
                Current =
                    null
            };

        var authorized =
            await AuthorizeAsync(
                securityContext,
                ArtyPermissions.Assessment.View);

        Assert.False(
            authorized);
    }

    [Fact]
    public async Task UnknownPermission_FailsClosedEvenWhenContextContainsIt()
    {
        const string unknownPermission =
            "unknown.permission";

        var securityContext =
            new TestCurrentSecurityContext
            {
                Current =
                    CreateContext(
                        unknownPermission)
            };

        var authorized =
            await AuthorizeAsync(
                securityContext,
                unknownPermission);

        Assert.False(
            authorized);
    }

    [Fact]
    public async Task RemovedPermission_StopsAuthorizingImmediately()
    {
        var securityContext =
            new TestCurrentSecurityContext
            {
                Current =
                    CreateContext(
                        ArtyPermissions.Artifact.View)
            };

        var beforeRemoval =
            await AuthorizeAsync(
                securityContext,
                ArtyPermissions.Artifact.View);

        Assert.True(
            beforeRemoval);

        securityContext.Current =
            CreateContext();

        var afterRemoval =
            await AuthorizeAsync(
                securityContext,
                ArtyPermissions.Artifact.View);

        Assert.False(
            afterRemoval);
    }

    private static async Task<bool>
        AuthorizeAsync(
            ICurrentSecurityContext securityContext,
            string permission)
    {
        var requirement =
            new PermissionRequirement(
                permission);

        var authorizationContext =
            new AuthorizationHandlerContext(
                new[]
                {
                    requirement
                },
                new ClaimsPrincipal(
                    new ClaimsIdentity(
                        authenticationType:
                            "Test")),
                resource: null);

        var handler =
            new PermissionAuthorizationHandler(
                securityContext);

        await handler.HandleAsync(
            authorizationContext);

        return
            authorizationContext.HasSucceeded;
    }

    private static ActiveSecurityContext
        CreateContext(
            params string[] permissions)
    {
        return new ActiveSecurityContext(
            UserId:
                Guid.NewGuid(),

            TargetOrganizationId:
                Guid.NewGuid(),

            ActorOrganizationId:
                null,

            AssessmentId:
                null,

            AccessPath:
                AccessPath.DirectMember,

            Designation:
                null,

            AccessGrantId:
                null,

            Permissions:
                new HashSet<string>(
                    permissions,
                    StringComparer.Ordinal));
    }

    private sealed class
        TestCurrentSecurityContext
        : ICurrentSecurityContext
    {
        public ActiveSecurityContext?
            Current { get; set; }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            return Task.FromResult(
                Current);
        }
    }
}
