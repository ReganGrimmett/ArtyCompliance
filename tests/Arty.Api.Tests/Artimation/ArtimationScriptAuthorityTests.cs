using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationScriptAuthorityTests
{
    [Fact]
    public void Direct_owner_with_effective_permission_is_authorized()
    {
        var organizationId = Guid.NewGuid();

        var result =
            ArtimationScriptAuthority.RequireOwner(
                Context(
                    organizationId,
                    AccessPath.DirectMember,
                    null,
                    P.Script.View),
                organizationId,
                P.Script.View);

        Assert.Equal(
            organizationId,
            result.Actor.ActorOrganizationId);
    }

    [Fact]
    public void Missing_permission_is_denied()
    {
        var organizationId = Guid.NewGuid();

        Assert.Throws<UnauthorizedAccessException>(
            () =>
                ArtimationScriptAuthority.RequireOwner(
                    Context(
                        organizationId,
                        AccessPath.DirectMember,
                        null),
                    organizationId,
                    P.Script.View));
    }

    [Fact]
    public void External_grant_is_denied()
    {
        var organizationId = Guid.NewGuid();

        Assert.Throws<UnauthorizedAccessException>(
            () =>
                ArtimationScriptAuthority.RequireOwner(
                    Context(
                        organizationId,
                        AccessPath.ExternalGrant,
                        Guid.NewGuid(),
                        P.Script.View),
                    organizationId,
                    P.Script.View));
    }

    [Fact]
    public void Provider_delegated_source_access_is_denied()
    {
        var organizationId = Guid.NewGuid();

        Assert.Throws<UnauthorizedAccessException>(
            () =>
                ArtimationScriptAuthority.RequireOwner(
                    Context(
                        organizationId,
                        AccessPath.ProviderDelegated,
                        Guid.NewGuid(),
                        P.Script.View),
                    organizationId,
                    P.Script.View));
    }

    private static ActiveSecurityContext Context(
        Guid targetOrganizationId,
        AccessPath path,
        Guid? grantId,
        params string[] permissions)
    {
        var actorOrganizationId =
            path == AccessPath.DirectMember
                ? targetOrganizationId
                : Guid.NewGuid();

        return new(
            Guid.NewGuid(),
            targetOrganizationId,
            actorOrganizationId,
            null,
            path,
            null,
            grantId,
            permissions.ToHashSet(
                StringComparer.Ordinal));
    }
}