using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class ActiveWorkspaceContextValidityTests
{
    [Fact]
    public async Task DirectContext_DisabledUser_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateDirectScenarioAsync(db);

        scenario.User.IsActive = false;

        await db.SaveChangesAsync();

        var current =
            await CreateDirectService(
                    db,
                    scenario.User,
                    scenario.Organization)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task DirectContext_DisabledOrganization_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateDirectScenarioAsync(db);

        scenario.Organization.IsActive = false;

        await db.SaveChangesAsync();

        var current =
            await CreateDirectService(
                    db,
                    scenario.User,
                    scenario.Organization)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task DirectContext_WrongTargetOrganization_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateDirectScenarioAsync(db);

        var current =
            await CreateService(
                    db,
                    scenario.User.Id,
                    Guid.NewGuid(),
                    AccessPath.DirectMember,
                    accessGrantId: null)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ExternalContext_RevokedGrant_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateExternalScenarioAsync(db);

        scenario.Grant.RevokedAtUtc =
            DateTime.UtcNow;

        await db.SaveChangesAsync();

        var current =
            await CreateDelegatedService(
                    db,
                    scenario.User,
                    scenario.Customer,
                    scenario.Grant)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ExternalContext_ExpiredGrant_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateExternalScenarioAsync(db);

        scenario.Grant.ExpiresAtUtc =
            DateTime.UtcNow.AddMinutes(-1);

        await db.SaveChangesAsync();

        var current =
            await CreateDelegatedService(
                    db,
                    scenario.User,
                    scenario.Customer,
                    scenario.Grant)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ExternalContext_DisabledTargetOrganization_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateExternalScenarioAsync(db);

        scenario.Customer.IsActive = false;

        await db.SaveChangesAsync();

        var current =
            await CreateDelegatedService(
                    db,
                    scenario.User,
                    scenario.Customer,
                    scenario.Grant)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ExternalContext_WrongAccessGrant_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateExternalScenarioAsync(db);

        var current =
            await CreateService(
                    db,
                    scenario.User.Id,
                    scenario.Customer.Id,
                    AccessPath.ExternalGrant,
                    Guid.NewGuid())
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ProviderContext_RevokedRelationship_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        scenario.Relationship.RevokedAtUtc =
            DateTime.UtcNow;

        await db.SaveChangesAsync();

        var current =
            await CreateProviderService(
                    db,
                    scenario)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ProviderContext_ExpiredRelationship_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        scenario.Relationship.ExpiresAtUtc =
            DateTime.UtcNow.AddMinutes(-1);

        await db.SaveChangesAsync();

        var current =
            await CreateProviderService(
                    db,
                    scenario)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ProviderContext_DisabledActorOrganization_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        scenario.Provider.IsActive = false;

        await db.SaveChangesAsync();

        var current =
            await CreateProviderService(
                    db,
                    scenario)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    [Fact]
    public async Task ProviderContext_RemovedActorMembership_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        db.OrganizationMemberships.Remove(
            scenario.ActorMembership);

        await db.SaveChangesAsync();

        var current =
            await CreateProviderService(
                    db,
                    scenario)
                .GetCurrentAsync();

        Assert.Null(current);
    }

    private static HttpCurrentSecurityContext
        CreateDirectService(
            ArtyDbContext db,
            User user,
            Organization organization)
    {
        return CreateService(
            db,
            user.Id,
            organization.Id,
            AccessPath.DirectMember,
            accessGrantId: null);
    }

    private static HttpCurrentSecurityContext
        CreateDelegatedService(
            ArtyDbContext db,
            User user,
            Organization organization,
            ThirdPartyAccessGrant grant)
    {
        return CreateService(
            db,
            user.Id,
            organization.Id,
            grant.AccessPath,
            grant.Id);
    }

    private static HttpCurrentSecurityContext
        CreateProviderService(
            ArtyDbContext db,
            ProviderScenario scenario)
    {
        return CreateService(
            db,
            scenario.User.Id,
            scenario.Client.Id,
            AccessPath.ProviderDelegated,
            scenario.Grant.Id);
    }

    private static HttpCurrentSecurityContext
        CreateService(
            ArtyDbContext db,
            string userId,
            Guid targetOrganizationId,
            AccessPath accessPath,
            Guid? accessGrantId)
    {
        var claims =
            new List<Claim>
            {
                new(
                    ClaimTypes.NameIdentifier,
                    userId),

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

        var principal =
            new ClaimsPrincipal(
                new ClaimsIdentity(
                    claims,
                    authenticationType: "Test"));

        var accessor =
            new HttpContextAccessor
            {
                HttpContext =
                    new DefaultHttpContext
                    {
                        User = principal
                    }
            };

        return new HttpCurrentSecurityContext(
            accessor,
            db);
    }

    private static async Task<DirectScenario>
        CreateDirectScenarioAsync(
            ArtyDbContext db)
    {
        var user =
            CreateUser(
                "Direct User");

        var organization =
            CreateOrganization(
                "Direct Organization");

        var role =
            CreateRole(
                "Direct Role");

        var membership =
            new OrganizationMembership
            {
                UserId =
                    user.Id,

                User =
                    user,

                OrganizationId =
                    organization.Id,

                Organization =
                    organization,

                RoleId =
                    role.Id,

                Role =
                    role
            };

        db.AddRange(
            user,
            organization,
            role,
            membership);

        await db.SaveChangesAsync();

        return new DirectScenario(
            user,
            organization);
    }

    private static async Task<ExternalScenario>
        CreateExternalScenarioAsync(
            ArtyDbContext db)
    {
        var user =
            CreateUser(
                "External User");

        var customer =
            CreateOrganization(
                "External Customer");

        var role =
            CreateRole(
                "External Role");

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId =
                    user.Id,

                User =
                    user,

                TargetOrganizationId =
                    customer.Id,

                TargetOrganization =
                    customer,

                RoleId =
                    role.Id,

                Role =
                    role,

                AccessPath =
                    AccessPath.ExternalGrant,

                Designation =
                    AccessDesignation.Reviewer,

                IsActive =
                    true,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-5)
            };

        db.AddRange(
            user,
            customer,
            role,
            grant);

        await db.SaveChangesAsync();

        return new ExternalScenario(
            user,
            customer,
            grant);
    }

    private static async Task<ProviderScenario>
        CreateProviderScenarioAsync(
            ArtyDbContext db)
    {
        var user =
            CreateUser(
                "Provider User");

        var provider =
            CreateOrganization(
                "Provider Organization");

        var client =
            CreateOrganization(
                "Provider Client");

        var providerRole =
            CreateRole(
                "Provider Member");

        var delegatedRole =
            CreateRole(
                "Client Consultant");

        var actorMembership =
            new OrganizationMembership
            {
                UserId =
                    user.Id,

                User =
                    user,

                OrganizationId =
                    provider.Id,

                Organization =
                    provider,

                RoleId =
                    providerRole.Id,

                Role =
                    providerRole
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

                IsActive =
                    true,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-5)
            };

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId =
                    user.Id,

                User =
                    user,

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

                RoleId =
                    delegatedRole.Id,

                Role =
                    delegatedRole,

                AccessPath =
                    AccessPath.ProviderDelegated,

                Designation =
                    AccessDesignation.Consultant,

                IsActive =
                    true,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-5)
            };

        db.AddRange(
            user,
            provider,
            client,
            providerRole,
            delegatedRole,
            actorMembership,
            relationship,
            grant);

        await db.SaveChangesAsync();

        return new ProviderScenario(
            user,
            provider,
            client,
            actorMembership,
            relationship,
            grant);
    }

    private static User CreateUser(
        string displayName)
    {
        return new User
        {
            Id =
                Guid.NewGuid().ToString(),

            Email =
                $"{Guid.NewGuid():N}@example.test",

            DisplayName =
                displayName,

            IsActive =
                true
        };
    }

    private static Organization CreateOrganization(
        string name)
    {
        return new Organization
        {
            Id =
                Guid.NewGuid(),

            Name =
                name,

            Slug =
                $"org-{Guid.NewGuid():N}",

            IsActive =
                true
        };
    }

    private static ArtyRole CreateRole(
        string name)
    {
        return new ArtyRole
        {
            Id =
                Guid.NewGuid(),

            Name =
                name,

            Scope =
                "Organization"
        };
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

    private sealed record DirectScenario(
        User User,
        Organization Organization);

    private sealed record ExternalScenario(
        User User,
        Organization Customer,
        ThirdPartyAccessGrant Grant);

    private sealed record ProviderScenario(
        User User,
        Organization Provider,
        Organization Client,
        OrganizationMembership ActorMembership,
        OrganizationRelationship Relationship,
        ThirdPartyAccessGrant Grant);
}
