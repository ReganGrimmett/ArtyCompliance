using System.Security.Claims;
using Arty.Api.Authorization;
using Arty.Api.Data.Entities;
using Arty.Application.Security;
using Arty.Contracts.Identity;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Arty.Api.Tests.Assurance;

public sealed class AssuranceScopeContractTests
{
    [Fact]
    public async Task Matching_assessment_route_authorizes()
    {
        var assessmentId =
            Guid.NewGuid();

        var result =
            await AuthorizeAsync(
                assessmentId,
                assessmentId.ToString());

        Assert.True(
            result.HasSucceeded);
    }

    [Fact]
    public async Task Mismatching_assessment_route_fails_closed()
    {
        var result =
            await AuthorizeAsync(
                Guid.NewGuid(),
                Guid.NewGuid().ToString());

        Assert.False(
            result.HasSucceeded);
    }

    [Fact]
    public async Task Missing_assessment_route_fails_closed()
    {
        var result =
            await AuthorizeAsync(
                Guid.NewGuid(),
                routeAssessmentId: null);

        Assert.False(
            result.HasSucceeded);
    }

    [Fact]
    public void Assessment_scope_is_exposed_by_canonical_contract_types()
    {
        Assert.NotNull(
            typeof(ThirdPartyAccessGrant)
                .GetProperty(
                    nameof(
                        ThirdPartyAccessGrant
                            .AssessmentId)));

        Assert.NotNull(
            typeof(CurrentSecurityContextResponse)
                .GetProperty(
                    nameof(
                        CurrentSecurityContextResponse
                            .AssessmentId)));
    }

    private static async Task<
        AuthorizationHandlerContext>
        AuthorizeAsync(
            Guid assessmentId,
            string? routeAssessmentId)
    {
        var security =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),

                TargetOrganizationId:
                    Guid.NewGuid(),

                ActorOrganizationId:
                    null,

                AssessmentId:
                    assessmentId,

                AccessPath:
                    AccessPath.ExternalGrant,

                Designation:
                    AccessDesignation.Assessor,

                AccessGrantId:
                    Guid.NewGuid(),

                Permissions:
                    new HashSet<string>(
                        new[]
                        {
                            ArtyPermissions
                                .Assurance
                                .View
                        },
                        StringComparer.Ordinal));

        var http =
            new DefaultHttpContext();

        if (routeAssessmentId is not null)
        {
            http.Request.RouteValues[
                "assessmentId"] =
                routeAssessmentId;
        }

        var accessor =
            new HttpContextAccessor
            {
                HttpContext =
                    http
            };

        var requirement =
            new PermissionRequirement(
                ArtyPermissions.Assurance.View);

        var principal =
            new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(
                            ClaimTypes.NameIdentifier,
                            security.UserId.ToString())
                    },
                    "test"));

        var context =
            new AuthorizationHandlerContext(
                new[]
                {
                    requirement
                },
                principal,
                resource: null);

        var handler =
            new PermissionAuthorizationHandler(
                new StaticSecurityContext(
                    security),
                auditWriter: null,
                httpContextAccessor:
                    accessor);

        await handler.HandleAsync(
            context);

        return context;
    }

    private sealed class StaticSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _context;

        public StaticSecurityContext(
            ActiveSecurityContext context)
        {
            _context =
                context;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default) =>
            Task.FromResult<
                ActiveSecurityContext?>(
                    _context);
    }
}