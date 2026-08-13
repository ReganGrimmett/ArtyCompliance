using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests;

public sealed class
    DefinitionSchemaActorContextFactoryTests
{
    [Fact]
    public void DirectMember_PreservesActorAndTargetContext()
    {
        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var current =
            new ActiveSecurityContext(
                UserId:
                    userId,

                TargetOrganizationId:
                    organizationId,

                ActorOrganizationId:
                    organizationId,

                AssessmentId:
                    null,

                AccessPath:
                    AccessPath.DirectMember,

                Designation:
                    null,

                AccessGrantId:
                    null,

                Permissions:
                    new HashSet<string>());

        var success =
            DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor);

        Assert.True(success);

        Assert.Equal(
            userId,
            actor.UserId);

        Assert.Equal(
            organizationId,
            actor.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            actor.AccessPath);

        Assert.Null(
            actor.Designation);

        Assert.Null(
            actor.AccessGrantId);
    }

    [Fact]
    public void ProviderDelegated_PreservesDelegatedAttribution()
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
                    new HashSet<string>());

        var success =
            DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    targetOrganizationId,
                    out var actor);

        Assert.True(success);

        Assert.Equal(
            actorOrganizationId,
            actor.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            actor.AccessPath);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            actor.Designation);

        Assert.Equal(
            accessGrantId,
            actor.AccessGrantId);
    }

    [Fact]
    public void ExternalGrant_PreservesNullActorOrganization()
    {
        var targetOrganizationId =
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
                    null,

                AssessmentId:
                    null,

                AccessPath:
                    AccessPath.ExternalGrant,

                Designation:
                    AccessDesignation.Reviewer,

                AccessGrantId:
                    accessGrantId,

                Permissions:
                    new HashSet<string>());

        var success =
            DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    targetOrganizationId,
                    out var actor);

        Assert.True(success);

        Assert.Null(
            actor.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ExternalGrant.ToString(),
            actor.AccessPath);

        Assert.Equal(
            AccessDesignation.Reviewer.ToString(),
            actor.Designation);

        Assert.Equal(
            accessGrantId,
            actor.AccessGrantId);
    }

    [Fact]
    public void WrongTargetOrganization_FailsClosed()
    {
        var current =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),

                TargetOrganizationId:
                    Guid.NewGuid(),

                ActorOrganizationId:
                    Guid.NewGuid(),

                AssessmentId:
                    null,

                AccessPath:
                    AccessPath.DirectMember,

                Designation:
                    null,

                AccessGrantId:
                    null,

                Permissions:
                    new HashSet<string>());

        var success =
            DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    Guid.NewGuid(),
                    out _);

        Assert.False(
            success);
    }
}