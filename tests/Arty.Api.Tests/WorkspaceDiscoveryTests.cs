using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class WorkspaceDiscoveryTests
{
    [Fact]
    public async Task GetWorkspacesAsync_ReturnsDirectMembership()
    {
        await using var db = CreateDb();

        var tenantId = Guid.NewGuid().ToString("D");
        var user = CreateUser();

        var organization = CreateOrganization(
            "Direct Organization",
            "direct-organization");

        AddEntraProvider(
            organization,
            tenantId);

        var role = CreateRole("Owner");

        db.AddRange(
            user,
            organization,
            role);

        db.OrganizationMemberships.Add(
            CreateMembership(
                user,
                organization,
                role));

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var workspaces =
            await resolver.GetWorkspacesAsync(
                user.Id,
                tenantId);

        var workspace =
            Assert.Single(workspaces);

        Assert.Equal(
            organization.Id,
            workspace.TargetOrganizationId);

        Assert.Equal(
            organization.Id,
            workspace.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            workspace.AccessPath);

        Assert.Null(workspace.AccessGrantId);
    }

    [Fact]
    public async Task GetWorkspacesAsync_ReturnsProviderDelegatedClient()
    {
        await using var db = CreateDb();

        var tenantId = Guid.NewGuid().ToString("D");
        var user = CreateUser();

        var provider = CreateOrganization(
            "Provider",
            "provider");

        var client = CreateOrganization(
            "Client",
            "client");

        AddEntraProvider(
            provider,
            tenantId);

        var role =
            CreateRole("Consultant");

        var membership =
            CreateMembership(
                user,
                provider,
                role);

        var relationship =
            new OrganizationRelationship
            {
                SourceOrganizationId =
                    provider.Id,
                SourceOrganization =
                    provider,

                TargetOrganizationId =
                    client.Id,
                TargetOrganization =
                    client,

                RelationshipType =
                    OrganizationRelationshipType.ProviderClient,

                IsActive = true,
                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-1)
            };

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId = user.Id,
                User = user,

                TargetOrganizationId =
                    client.Id,
                TargetOrganization =
                    client,

                ActorOrganizationId =
                    provider.Id,
                ActorOrganization =
                    provider,

                OrganizationRelationshipId =
                    relationship.Id,
                OrganizationRelationship =
                    relationship,

                RoleId = role.Id,
                Role = role,

                AccessPath =
                    AccessPath.ProviderDelegated,

                Designation =
                    AccessDesignation.Consultant,

                IsActive = true,
                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-1)
            };

        db.AddRange(
            user,
            provider,
            client,
            role,
            membership,
            relationship,
            grant);

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var workspaces =
            await resolver.GetWorkspacesAsync(
                user.Id,
                tenantId);

        Assert.Equal(
            2,
            workspaces.Count);

        var delegated =
            Assert.Single(
                workspaces,
                x =>
                    x.AccessPath ==
                    AccessPath.ProviderDelegated.ToString());

        Assert.Equal(
            client.Id,
            delegated.TargetOrganizationId);

        Assert.Equal(
            provider.Id,
            delegated.ActorOrganizationId);

        Assert.Equal(
            grant.Id,
            delegated.AccessGrantId);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            delegated.Designation);
    }

    [Fact]
    public async Task GetWorkspacesAsync_ReturnsExternalGrant()
    {
        await using var db = CreateDb();

        var tenantId = Guid.NewGuid().ToString("D");
        var user = CreateUser();

        var customer = CreateOrganization(
            "Customer",
            "customer");

        var role =
            CreateRole("Assessor");

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId = user.Id,
                User = user,

                TargetOrganizationId =
                    customer.Id,
                TargetOrganization =
                    customer,

                RoleId = role.Id,
                Role = role,

                AccessPath =
                    AccessPath.ExternalGrant,

                Designation =
                    AccessDesignation.Assessor,

                IsActive = true,
                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-1)
            };

        db.AddRange(
            user,
            customer,
            role,
            grant);

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var workspaces =
            await resolver.GetWorkspacesAsync(
                user.Id,
                tenantId);

        var workspace =
            Assert.Single(workspaces);

        Assert.Equal(
            customer.Id,
            workspace.TargetOrganizationId);

        Assert.Null(
            workspace.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ExternalGrant.ToString(),
            workspace.AccessPath);

        Assert.Equal(
            AccessDesignation.Assessor.ToString(),
            workspace.Designation);

        Assert.Equal(
            grant.Id,
            workspace.AccessGrantId);
    }

    [Theory]
    [InlineData("revoked-grant")]
    [InlineData("expired-grant")]
    [InlineData("future-grant")]
    [InlineData("revoked-relationship")]
    [InlineData("wrong-entra-tenant")]
    public async Task GetWorkspacesAsync_HidesInvalidProviderDelegation(
        string mode)
    {
        await using var db = CreateDb();

        var tenantId = Guid.NewGuid().ToString("D");
        var user = CreateUser();

        var provider = CreateOrganization(
            "Provider",
            "provider");

        var client = CreateOrganization(
            "Client",
            "client");

        AddEntraProvider(
            provider,
            tenantId);

        var role =
            CreateRole("Consultant");

        var membership =
            CreateMembership(
                user,
                provider,
                role);

        var relationship =
            new OrganizationRelationship
            {
                SourceOrganizationId =
                    provider.Id,
                SourceOrganization =
                    provider,

                TargetOrganizationId =
                    client.Id,
                TargetOrganization =
                    client,

                RelationshipType =
                    OrganizationRelationshipType.ProviderClient,

                IsActive = true,
                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-1)
            };

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId = user.Id,
                User = user,

                TargetOrganizationId =
                    client.Id,
                TargetOrganization =
                    client,

                ActorOrganizationId =
                    provider.Id,
                ActorOrganization =
                    provider,

                OrganizationRelationshipId =
                    relationship.Id,
                OrganizationRelationship =
                    relationship,

                RoleId = role.Id,
                Role = role,

                AccessPath =
                    AccessPath.ProviderDelegated,

                IsActive = true,
                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-1)
            };

        switch (mode)
        {
            case "revoked-grant":
                grant.RevokedAtUtc =
                    DateTime.UtcNow;
                break;

            case "expired-grant":
                grant.ExpiresAtUtc =
                    DateTime.UtcNow.AddMinutes(-1);
                break;

            case "future-grant":
                grant.EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(10);
                break;

            case "revoked-relationship":
                relationship.RevokedAtUtc =
                    DateTime.UtcNow;
                break;

            case "wrong-entra-tenant":
                tenantId =
                    Guid.NewGuid().ToString("D");
                break;
        }

        db.AddRange(
            user,
            provider,
            client,
            role,
            membership,
            relationship,
            grant);

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var workspaces =
            await resolver.GetWorkspacesAsync(
                user.Id,
                tenantId);

        Assert.DoesNotContain(
            workspaces,
            x =>
                x.AccessPath ==
                AccessPath.ProviderDelegated.ToString());
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(options);
    }

    private static User CreateUser()
    {
        return new User
        {
            Id =
                Guid.NewGuid().ToString(),

            Email =
                "workspace.user@example.test",

            DisplayName =
                "Workspace User",

            IsActive =
                true
        };
    }

    private static Organization CreateOrganization(
        string name,
        string slug)
    {
        return new Organization
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            IsActive = true
        };
    }

    private static ArtyRole CreateRole(
        string name)
    {
        return new ArtyRole
        {
            Id = Guid.NewGuid(),
            Name = name,
            Scope = "Organization"
        };
    }

    private static OrganizationMembership CreateMembership(
        User user,
        Organization organization,
        ArtyRole role)
    {
        return new OrganizationMembership
        {
            UserId = user.Id,
            User = user,

            OrganizationId =
                organization.Id,

            Organization =
                organization,

            RoleId =
                role.Id,

            Role =
                role
        };
    }

    private static void AddEntraProvider(
        Organization organization,
        string tenantId)
    {
        organization.IdentityProviders.Add(
            new OrganizationIdentityProvider
            {
                OrganizationId =
                    organization.Id,

                Organization =
                    organization,

                ProviderType =
                    IdentityProviderType.MicrosoftEntra,

                Issuer =
                    "https://login.microsoftonline.com/test/v2.0",

                ExternalTenantId =
                    tenantId,

                IsEnabled =
                    true,

                RequireSso =
                    true
            });
    }
}