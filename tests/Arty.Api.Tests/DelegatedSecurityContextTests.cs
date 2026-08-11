using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class DelegatedSecurityContextTests
{
    [Fact]
    public async Task ValidProviderDelegation_ResolvesDelegatedContext()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        var service =
            new HttpCurrentSecurityContext(
                CreateDelegatedAccessor(
                    Guid.Parse(scenario.User.Id),
                    scenario.Client.Id,
                    AccessPath.ProviderDelegated,
                    scenario.Grant.Id),
                db);

        var current =
            await service.GetCurrentAsync();

        Assert.NotNull(current);

        Assert.Equal(
            Guid.Parse(scenario.User.Id),
            current.UserId);

        Assert.Equal(
            scenario.Client.Id,
            current.TargetOrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            current.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated,
            current.AccessPath);

        Assert.Equal(
            AccessDesignation.Consultant,
            current.Designation);

        Assert.Equal(
            scenario.Grant.Id,
            current.AccessGrantId);

        Assert.Contains(
            "artifact.view",
            current.Permissions);
    }

    [Theory]
    [InlineData("grant-inactive")]
    [InlineData("grant-revoked")]
    [InlineData("grant-expired")]
    [InlineData("grant-future")]
    [InlineData("provider-membership-removed")]
    [InlineData("relationship-revoked")]
    [InlineData("relationship-expired")]
    [InlineData("relationship-future")]
    [InlineData("relationship-wrong-actor")]
    [InlineData("actor-inactive")]
    [InlineData("target-inactive")]
    [InlineData("wrong-target-claim")]
    public async Task InvalidProviderDelegation_ReturnsNull(
        string failureMode)
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        var selectedTargetOrganizationId =
            scenario.Client.Id;

        var now = DateTime.UtcNow;

        switch (failureMode)
        {
            case "grant-inactive":
                scenario.Grant.IsActive = false;
                break;

            case "grant-revoked":
                scenario.Grant.RevokedAtUtc = now;
                break;

            case "grant-expired":
                scenario.Grant.ExpiresAtUtc =
                    now.AddMinutes(-1);
                break;

            case "grant-future":
                scenario.Grant.EffectiveFromUtc =
                    now.AddMinutes(5);
                break;

            case "provider-membership-removed":
                db.OrganizationMemberships.Remove(
                    scenario.Membership);
                break;

            case "relationship-revoked":
                scenario.Relationship.RevokedAtUtc = now;
                break;

            case "relationship-expired":
                scenario.Relationship.ExpiresAtUtc =
                    now.AddMinutes(-1);
                break;

            case "relationship-future":
                scenario.Relationship.EffectiveFromUtc =
                    now.AddMinutes(5);
                break;

            case "relationship-wrong-actor":
                scenario.Relationship.SourceOrganizationId =
                    scenario.Other.Id;

                scenario.Relationship.SourceOrganization =
                    scenario.Other;
                break;

            case "actor-inactive":
                scenario.Provider.IsActive = false;
                break;

            case "target-inactive":
                scenario.Client.IsActive = false;
                break;

            case "wrong-target-claim":
                selectedTargetOrganizationId =
                    Guid.NewGuid();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown failure mode: {failureMode}");
        }

        await db.SaveChangesAsync();

        var service =
            new HttpCurrentSecurityContext(
                CreateDelegatedAccessor(
                    Guid.Parse(scenario.User.Id),
                    selectedTargetOrganizationId,
                    AccessPath.ProviderDelegated,
                    scenario.Grant.Id),
                db);

        var current =
            await service.GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ValidExternalGrant_ResolvesWithoutActorOrganization()
    {
        await using var db = CreateDb();

        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId.ToString(),
            Email = "assessor@example.test",
            DisplayName = "External Assessor",
            IsActive = true
        };

        var target = CreateOrganization(
            "Customer Organization",
            "customer-organization");

        var permission = new Permission
        {
            Name = "assessment.view",
            Module = "assessment"
        };

        var role = CreateRole(
            "External Assessor");

        AddPermission(
            role,
            permission);

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId = user.Id,
                User = user,

                TargetOrganizationId =
                    target.Id,

                TargetOrganization =
                    target,

                ActorOrganizationId =
                    null,

                OrganizationRelationshipId =
                    null,

                OrganizationRelationship =
                    null,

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
            target,
            permission,
            role,
            grant);

        await db.SaveChangesAsync();

        var service =
            new HttpCurrentSecurityContext(
                CreateDelegatedAccessor(
                    userId,
                    target.Id,
                    AccessPath.ExternalGrant,
                    grant.Id),
                db);

        var current =
            await service.GetCurrentAsync();

        Assert.NotNull(current);

        Assert.Equal(
            target.Id,
            current.TargetOrganizationId);

        Assert.Null(
            current.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ExternalGrant,
            current.AccessPath);

        Assert.Equal(
            AccessDesignation.Assessor,
            current.Designation);

        Assert.Equal(
            grant.Id,
            current.AccessGrantId);

        Assert.Contains(
            "assessment.view",
            current.Permissions);
    }

    [Fact]
    public async Task DelegatedContextWithoutGrantId_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        var accessor =
            CreateDelegatedAccessor(
                Guid.Parse(scenario.User.Id),
                scenario.Client.Id,
                AccessPath.ProviderDelegated,
                accessGrantId: null);

        var service =
            new HttpCurrentSecurityContext(
                accessor,
                db);

        var current =
            await service.GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task LegacyDirectMemberToken_RemainsSupported()
    {
        await using var db = CreateDb();

        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId.ToString(),
            Email = "member@example.test",
            DisplayName = "Direct Member",
            IsActive = true
        };

        var organization =
            CreateOrganization(
                "Direct Organization",
                "direct-organization");

        var permission =
            new Permission
            {
                Name = "organization.view",
                Module = "organization"
            };

        var role =
            CreateRole(
                "Direct Role");

        AddPermission(
            role,
            permission);

        var membership =
            new OrganizationMembership
            {
                UserId = user.Id,
                User = user,

                OrganizationId =
                    organization.Id,

                Organization =
                    organization,

                RoleId = role.Id,
                Role = role
            };

        db.AddRange(
            user,
            organization,
            permission,
            role,
            membership);

        await db.SaveChangesAsync();

        var service =
            new HttpCurrentSecurityContext(
                CreateLegacyDirectAccessor(
                    userId,
                    organization.Id),
                db);

        var current =
            await service.GetCurrentAsync();

        Assert.NotNull(current);

        Assert.Equal(
            AccessPath.DirectMember,
            current.AccessPath);

        Assert.Equal(
            organization.Id,
            current.TargetOrganizationId);

        Assert.Equal(
            organization.Id,
            current.ActorOrganizationId);

        Assert.Null(
            current.AccessGrantId);

        Assert.Contains(
            "organization.view",
            current.Permissions);
    }

    private static async Task<ProviderScenario>
        CreateProviderScenarioAsync(
            ArtyDbContext db)
    {
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId.ToString(),
            Email = "provider.user@example.test",
            DisplayName = "Provider User",
            IsActive = true
        };

        var provider =
            CreateOrganization(
                "Provider Organization",
                "provider-organization");

        var client =
            CreateOrganization(
                "Client Organization",
                "client-organization");

        var other =
            CreateOrganization(
                "Other Organization",
                "other-organization");

        var permission =
            new Permission
            {
                Name = "artifact.view",
                Module = "artifact"
            };

        var role =
            CreateRole(
                "Delegated Consultant");

        AddPermission(
            role,
            permission);

        var membership =
            new OrganizationMembership
            {
                UserId = user.Id,
                User = user,

                OrganizationId =
                    provider.Id,

                Organization =
                    provider,

                RoleId = role.Id,
                Role = role
            };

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
            other,
            permission,
            role,
            membership,
            relationship,
            grant);

        await db.SaveChangesAsync();

        return new ProviderScenario(
            user,
            provider,
            client,
            other,
            membership,
            relationship,
            grant);
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(
            options);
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

    private static void AddPermission(
        ArtyRole role,
        Permission permission)
    {
        role.RolePermissions.Add(
            new RolePermission
            {
                Role = role,
                RoleId = role.Id,

                Permission = permission,
                PermissionId = permission.Id
            });
    }

    private static IHttpContextAccessor
        CreateDelegatedAccessor(
            Guid userId,
            Guid targetOrganizationId,
            AccessPath accessPath,
            Guid? accessGrantId)
    {
        var claims =
            new List<Claim>
            {
                new(
                    ClaimTypes.NameIdentifier,
                    userId.ToString()),

                new(
                    "organizationId",
                    targetOrganizationId.ToString()),

                new(
                    "targetOrganizationId",
                    targetOrganizationId.ToString()),

                new(
                    "accessPath",
                    accessPath.ToString())
            };

        if (accessGrantId.HasValue)
        {
            claims.Add(
                new Claim(
                    "accessGrantId",
                    accessGrantId.Value.ToString()));
        }

        var identity =
            new ClaimsIdentity(
                claims,
                "Test");

        return new HttpContextAccessor
        {
            HttpContext =
                new DefaultHttpContext
                {
                    User =
                        new ClaimsPrincipal(
                            identity)
                }
        };
    }

    private static IHttpContextAccessor
        CreateLegacyDirectAccessor(
            Guid userId,
            Guid organizationId)
    {
        var identity =
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        userId.ToString()),

                    new Claim(
                        "organizationId",
                        organizationId.ToString())
                },
                "Test");

        return new HttpContextAccessor
        {
            HttpContext =
                new DefaultHttpContext
                {
                    User =
                        new ClaimsPrincipal(
                            identity)
                }
        };
    }

    private sealed record ProviderScenario(
        User User,
        Organization Provider,
        Organization Client,
        Organization Other,
        OrganizationMembership Membership,
        OrganizationRelationship Relationship,
        ThirdPartyAccessGrant Grant);
}