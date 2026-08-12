using System.Security.Claims;
using Arty.Api.Authorization;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;

namespace Arty.Api.Tests.Auditing;

public sealed class PermissionAuthorizationAuditTests
{
    [Fact]
    public async Task MissingPermission_IsAuditedWithSecurityContext()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var actorOrganizationId =
            Guid.NewGuid();

        var accessGrantId =
            Guid.NewGuid();

        var current =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),

                TargetOrganizationId:
                    targetOrganizationId,

                ActorOrganizationId:
                    actorOrganizationId,

                AssessmentId:
                    null,

                AccessPath:
                    AccessPath.ProviderDelegated,

                Designation:
                    AccessDesignation.Consultant,

                AccessGrantId:
                    accessGrantId,

                Permissions:
                    new HashSet<string>(
                        new[]
                        {
                            ArtyPermissions.Artifact.View
                        },
                        StringComparer.Ordinal));

        var securityContext =
            new FakeCurrentSecurityContext(
                current);

        var auditWriter =
            new CapturingAuditWriter();

        var handler =
            new PermissionAuthorizationHandler(
                securityContext,
                auditWriter);

        var requirement =
            new PermissionRequirement(
                ArtyPermissions.Artifact.Approve);

        var authorizationContext =
            CreateAuthorizationContext(
                requirement,
                "principal-user");

        await handler.HandleAsync(
            authorizationContext);

        Assert.False(
            authorizationContext.HasSucceeded);

        var auditEvent =
            Assert.Single(
                auditWriter.Requests);

        Assert.Equal(
            SecurityAuditEventTypes
                .PermissionDenied,
            auditEvent.EventType);

        Assert.Equal(
            SecurityAuditOutcomes.Denied,
            auditEvent.Outcome);

        Assert.Equal(
            current.UserId.ToString(),
            auditEvent.UserId);

        Assert.Equal(
            targetOrganizationId,
            auditEvent.TargetOrganizationId);

        Assert.Equal(
            actorOrganizationId,
            auditEvent.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            auditEvent.AccessPath);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            auditEvent.Designation);

        Assert.Equal(
            accessGrantId,
            auditEvent.AccessGrantId);

        Assert.Equal(
            ArtyPermissions.Artifact.Approve,
            auditEvent.Permission);
    }

    [Fact]
    public async Task MissingSecurityContext_IsAuditedWithPrincipalIdentity()
    {
        var securityContext =
            new FakeCurrentSecurityContext(
                current: null);

        var auditWriter =
            new CapturingAuditWriter();

        var handler =
            new PermissionAuthorizationHandler(
                securityContext,
                auditWriter);

        var requirement =
            new PermissionRequirement(
                ArtyPermissions.Assessment.Manage);

        var authorizationContext =
            CreateAuthorizationContext(
                requirement,
                "principal-user");

        await handler.HandleAsync(
            authorizationContext);

        Assert.False(
            authorizationContext.HasSucceeded);

        var auditEvent =
            Assert.Single(
                auditWriter.Requests);

        Assert.Equal(
            "principal-user",
            auditEvent.UserId);

        Assert.Null(
            auditEvent.TargetOrganizationId);

        Assert.Equal(
            ArtyPermissions.Assessment.Manage,
            auditEvent.Permission);

        Assert.Contains(
            "security context",
            auditEvent.Reason!,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnknownPermission_IsDeniedAndAudited()
    {
        var auditWriter =
            new CapturingAuditWriter();

        var handler =
            new PermissionAuthorizationHandler(
                new FakeCurrentSecurityContext(
                    current: null),
                auditWriter);

        var requirement =
            new PermissionRequirement(
                "unknown.permission");

        var authorizationContext =
            CreateAuthorizationContext(
                requirement,
                "principal-user");

        await handler.HandleAsync(
            authorizationContext);

        Assert.False(
            authorizationContext.HasSucceeded);

        var auditEvent =
            Assert.Single(
                auditWriter.Requests);

        Assert.Equal(
            SecurityAuditEventTypes.PermissionDenied,
            auditEvent.EventType);

        Assert.Equal(
            "unknown.permission",
            auditEvent.Permission);

        Assert.Contains(
            "undefined permission",
            auditEvent.Reason!,
            StringComparison.OrdinalIgnoreCase);
    }

    private static AuthorizationHandlerContext
        CreateAuthorizationContext(
            PermissionRequirement requirement,
            string userId)
    {
        var identity =
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        userId)
                },
                authenticationType:
                    "Test");

        var principal =
            new ClaimsPrincipal(
                identity);

        return new AuthorizationHandlerContext(
            new[]
            {
                requirement
            },
            principal,
            resource: null);
    }

    private sealed class FakeCurrentSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext?
            _current;

        public FakeCurrentSecurityContext(
            ActiveSecurityContext? current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _current);
        }
    }

    private sealed class CapturingAuditWriter
        : ISecurityAuditWriter
    {
        public List<SecurityAuditWriteRequest>
            Requests { get; } = new();

        public Task WriteAsync(
            SecurityAuditWriteRequest request,
            CancellationToken cancellationToken = default)
        {
            Requests.Add(
                request);

            return Task.CompletedTask;
        }
    }
}
