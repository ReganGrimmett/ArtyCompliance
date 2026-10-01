using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRequestActorResolverTests
{
    [Fact]
    public void Direct_member_preserves_attributed_actor_and_target()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                target,
                AccessPath.DirectMember,
                accessGrantId:
                    null);

        var actor =
            ArtimationRequestActorResolver
                .Require(
                    current,
                    target);

        Assert.Equal(
            current.UserId,
            actor.UserId);

        Assert.Equal(
            target,
            actor.ActorOrganizationId);

        Assert.Equal(
            target,
            actor.TargetOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            actor.AccessPath);

        Assert.Null(
            actor.AccessGrantId);
    }

    [Fact]
    public void Provider_delegation_preserves_distinct_actor_target_and_grant()
    {
        var target =
            Guid.NewGuid();

        var provider =
            Guid.NewGuid();

        var grant =
            Guid.NewGuid();

        var current =
            Context(
                target,
                provider,
                AccessPath.ProviderDelegated,
                grant);

        var actor =
            ArtimationRequestActorResolver
                .Require(
                    current,
                    target);

        Assert.Equal(
            provider,
            actor.ActorOrganizationId);

        Assert.Equal(
            target,
            actor.TargetOrganizationId);

        Assert.Equal(
            grant,
            actor.AccessGrantId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            actor.AccessPath);
    }

    [Fact]
    public void Missing_actor_organization_is_denied()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                actorOrganizationId:
                    null,
                AccessPath.ProviderDelegated,
                Guid.NewGuid());

        Assert.Throws<
            UnauthorizedAccessException>(
            () =>
                ArtimationRequestActorResolver
                    .Require(
                        current,
                        target));
    }

    [Fact]
    public void Empty_user_identity_is_denied()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                target,
                AccessPath.DirectMember,
                accessGrantId:
                    null,
                userId:
                    Guid.Empty);

        Assert.Throws<
            UnauthorizedAccessException>(
            () =>
                ArtimationRequestActorResolver
                    .Require(
                        current,
                        target));
    }

    [Fact]
    public void Wrong_target_is_denied()
    {
        var activeTarget =
            Guid.NewGuid();

        var requestedTarget =
            Guid.NewGuid();

        var current =
            Context(
                activeTarget,
                activeTarget,
                AccessPath.DirectMember,
                accessGrantId:
                    null);

        Assert.Throws<
            UnauthorizedAccessException>(
            () =>
                ArtimationRequestActorResolver
                    .Require(
                        current,
                        requestedTarget));
    }

    [Fact]
    public void Direct_member_with_access_grant_is_denied()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                target,
                AccessPath.DirectMember,
                Guid.NewGuid());

        Assert.Throws<
            UnauthorizedAccessException>(
            () =>
                ArtimationRequestActorResolver
                    .Require(
                        current,
                        target));
    }

    [Fact]
    public void Provider_delegation_without_grant_is_denied()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                Guid.NewGuid(),
                AccessPath.ProviderDelegated,
                accessGrantId:
                    null);

        Assert.Throws<
            UnauthorizedAccessException>(
            () =>
                ArtimationRequestActorResolver
                    .Require(
                        current,
                        target));
    }

    [Fact]
    public void External_grant_is_denied_for_artimation_execution()
    {
        var target =
            Guid.NewGuid();

        var current =
            Context(
                target,
                Guid.NewGuid(),
                AccessPath.ExternalGrant,
                Guid.NewGuid());

        Assert.Throws<
            UnauthorizedAccessException>(
            () =>
                ArtimationRequestActorResolver
                    .Require(
                        current,
                        target));
    }

    private static ActiveSecurityContext Context(
        Guid targetOrganizationId,
        Guid? actorOrganizationId,
        AccessPath accessPath,
        Guid? accessGrantId,
        Guid? userId = null) =>
        new(
            UserId:
                userId ?? Guid.NewGuid(),
            TargetOrganizationId:
                targetOrganizationId,
            ActorOrganizationId:
                actorOrganizationId,
            AssessmentId:
                null,
            AccessPath:
                accessPath,
            Designation:
                null,
            AccessGrantId:
                accessGrantId,
            Permissions:
                new HashSet<string>(
                    ArtyPermissions.All,
                    StringComparer.Ordinal));
}