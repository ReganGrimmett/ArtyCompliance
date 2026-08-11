using System.IdentityModel.Tokens.Jwt;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Security;
using Arty.Contracts.Identity;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.Security;

public sealed class WorkspaceSelectionTests
{
    [Fact]
    public async Task SelectEntraWorkspaceAsync_DirectMember_ReturnsDirectContext()
    {
        await using var db = CreateDb();

        var tenantId =
            Guid.NewGuid().ToString("D");

        var user = CreateUser();

        var organization =
            CreateOrganization(
                "Direct Organization",
                "direct-organization");

        AddEntraProvider(
            organization,
            tenantId);

        var permission =
            CreatePermission(
                "organization.view",
                "organization");

        var role =
            CreateRole("Owner");

        AddPermission(
            role,
            permission);

        var membership =
            CreateMembership(
                user,
                organization,
                role);

        db.AddRange(
            user,
            organization,
            permission,
            role,
            membership);

        await db.SaveChangesAsync();

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                user.Id,
                tenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        organization.Id,

                    AccessPath =
                        AccessPath.DirectMember.ToString()
                });

        Assert.NotNull(response);

        Assert.Equal(
            organization.Id,
            response.TargetOrganizationId);

        Assert.Equal(
            organization.Id,
            response.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            response.AccessPath);

        Assert.Null(
            response.AccessGrantId);

        Assert.Contains(
            "organization.view",
            response.Permissions);
    }

    [Fact]
    public async Task SelectEntraWorkspaceAsync_DirectMember_JwtContainsExplicitContextClaims()
    {
        await using var db = CreateDb();

        var tenantId =
            Guid.NewGuid().ToString("D");

        var user =
            CreateUser();

        var organization =
            CreateOrganization(
                "Direct JWT Organization",
                "direct-jwt-organization");

        AddEntraProvider(
            organization,
            tenantId);

        var role =
            CreateRole("Owner");

        var membership =
            CreateMembership(
                user,
                organization,
                role);

        db.AddRange(
            user,
            organization,
            role,
            membership);

        await db.SaveChangesAsync();

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                user.Id,
                tenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        organization.Id,

                    AccessPath =
                        AccessPath.DirectMember.ToString()
                });

        Assert.NotNull(response);

        var token =
            new JwtSecurityTokenHandler()
                .ReadJwtToken(
                    response.Token);

        Assert.DoesNotContain(
            token.Claims,
            x => x.Type == "organizationId");

        Assert.Equal(
            organization.Id.ToString(),
            token.Claims.Single(x =>
                x.Type == "targetOrganizationId").Value);

        Assert.Equal(
            organization.Id.ToString(),
            token.Claims.Single(x =>
                x.Type == "actorOrganizationId").Value);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            token.Claims.Single(x =>
                x.Type == "accessPath").Value);

        Assert.DoesNotContain(
            token.Claims,
            x => x.Type == "designation");

        Assert.DoesNotContain(
            token.Claims,
            x => x.Type == "accessGrantId");
    }
    [Fact]
    public async Task SelectEntraWorkspaceAsync_ProviderDelegated_ReturnsDelegatedContext()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                scenario.User.Id,
                scenario.TenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.NotNull(response);

        Assert.Equal(
            scenario.Client.Id,
            response.TargetOrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            response.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            response.AccessPath);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            response.Designation);

        Assert.Equal(
            scenario.Grant.Id,
            response.AccessGrantId);

        Assert.Contains(
            "artifact.view",
            response.Permissions);
    }

    [Fact]
    public async Task SelectEntraWorkspaceAsync_ProviderDelegated_JwtContainsDelegatedClaims()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                scenario.User.Id,
                scenario.TenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.NotNull(response);

        var token =
            new JwtSecurityTokenHandler()
                .ReadJwtToken(
                    response.Token);

        Assert.DoesNotContain(
            token.Claims,
            x => x.Type == "organizationId");

        Assert.Equal(
            scenario.Client.Id.ToString(),
            token.Claims.Single(x =>
                x.Type == "targetOrganizationId").Value);

        Assert.Equal(
            scenario.Provider.Id.ToString(),
            token.Claims.Single(x =>
                x.Type == "actorOrganizationId").Value);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            token.Claims.Single(x =>
                x.Type == "accessPath").Value);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            token.Claims.Single(x =>
                x.Type == "designation").Value);

        Assert.Equal(
            scenario.Grant.Id.ToString(),
            token.Claims.Single(x =>
                x.Type == "accessGrantId").Value);
    }

    [Fact]
    public async Task SelectEntraWorkspaceAsync_ExternalGrant_ReturnsExternalContext()
    {
        await using var db = CreateDb();

        var tenantId =
            Guid.NewGuid().ToString("D");

        var user =
            CreateUser();

        var customer =
            CreateOrganization(
                "External Customer",
                "external-customer");

        var permission =
            CreatePermission(
                "assessment.view",
                "assessment");

        var role =
            CreateRole(
                "External Assessor");

        AddPermission(
            role,
            permission);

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
                    AccessDesignation.Assessor,

                IsActive =
                    true,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-1)
            };

        db.AddRange(
            user,
            customer,
            permission,
            role,
            grant);

        await db.SaveChangesAsync();

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                user.Id,
                tenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        customer.Id,

                    AccessPath =
                        AccessPath.ExternalGrant.ToString(),

                    AccessGrantId =
                        grant.Id
                });

        Assert.NotNull(response);

        Assert.Equal(
            customer.Id,
            response.TargetOrganizationId);

        Assert.Null(
            response.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ExternalGrant.ToString(),
            response.AccessPath);

        Assert.Equal(
            AccessDesignation.Assessor.ToString(),
            response.Designation);

        Assert.Equal(
            grant.Id,
            response.AccessGrantId);

        Assert.Contains(
            "assessment.view",
            response.Permissions);
    }

    [Fact]
    public async Task SelectEntraWorkspaceAsync_RevokedGrant_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        scenario.Grant.RevokedAtUtc =
            DateTime.UtcNow;

        await db.SaveChangesAsync();

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                scenario.User.Id,
                scenario.TenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.Null(response);
    }

    [Fact]
    public async Task SelectEntraWorkspaceAsync_WrongProviderTenant_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                scenario.User.Id,
                Guid.NewGuid().ToString("D"),
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.Null(response);
    }

    [Fact]
    public async Task SelectEntraWorkspaceAsync_DelegatedWithoutGrantId_ReturnsNull()
    {
        await using var db = CreateDb();

        var scenario =
            await CreateProviderScenarioAsync(db);

        var service =
            CreateService(db);

        var response =
            await service.SelectEntraWorkspaceAsync(
                scenario.User.Id,
                scenario.TenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        null
                });

        Assert.Null(response);
    }

    [Fact]
    public async Task SelectEntraWorkspaceAsync_SameTarget_DirectAndExternalRemainDistinct()
    {
        await using var db = CreateDb();

        var tenantId =
            Guid.NewGuid().ToString("D");

        var user =
            CreateUser();

        var organization =
            CreateOrganization(
                "Shared Target",
                "shared-target");

        AddEntraProvider(
            organization,
            tenantId);

        var directPermission =
            CreatePermission(
                "organization.manage",
                "organization");

        var externalPermission =
            CreatePermission(
                "assessment.view",
                "assessment");

        var directRole =
            CreateRole("Owner");

        var externalRole =
            CreateRole("Reviewer");

        AddPermission(
            directRole,
            directPermission);

        AddPermission(
            externalRole,
            externalPermission);

        var membership =
            CreateMembership(
                user,
                organization,
                directRole);

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId =
                    user.Id,

                User =
                    user,

                TargetOrganizationId =
                    organization.Id,

                TargetOrganization =
                    organization,

                RoleId =
                    externalRole.Id,

                Role =
                    externalRole,

                AccessPath =
                    AccessPath.ExternalGrant,

                Designation =
                    AccessDesignation.Reviewer,

                IsActive =
                    true,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddMinutes(-1)
            };

        db.AddRange(
            user,
            organization,
            directPermission,
            externalPermission,
            directRole,
            externalRole,
            membership,
            grant);

        await db.SaveChangesAsync();

        var service =
            CreateService(db);

        var direct =
            await service.SelectEntraWorkspaceAsync(
                user.Id,
                tenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        organization.Id,

                    AccessPath =
                        AccessPath.DirectMember.ToString()
                });

        var external =
            await service.SelectEntraWorkspaceAsync(
                user.Id,
                tenantId,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        organization.Id,

                    AccessPath =
                        AccessPath.ExternalGrant.ToString(),

                    AccessGrantId =
                        grant.Id
                });

        Assert.NotNull(direct);
        Assert.NotNull(external);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            direct.AccessPath);

        Assert.Equal(
            AccessPath.ExternalGrant.ToString(),
            external.AccessPath);

        Assert.Null(
            direct.AccessGrantId);

        Assert.Equal(
            grant.Id,
            external.AccessGrantId);

        Assert.Contains(
            "organization.manage",
            direct.Permissions);

        Assert.DoesNotContain(
            "assessment.view",
            direct.Permissions);

        Assert.Contains(
            "assessment.view",
            external.Permissions);

        Assert.DoesNotContain(
            "organization.manage",
            external.Permissions);
    }

    private static async Task<ProviderScenario>
        CreateProviderScenarioAsync(
            ArtyDbContext db)
    {
        var tenantId =
            Guid.NewGuid().ToString("D");

        var user =
            CreateUser();

        var provider =
            CreateOrganization(
                "Provider Organization",
                "provider-organization");

        var client =
            CreateOrganization(
                "Client Organization",
                "client-organization");

        AddEntraProvider(
            provider,
            tenantId);

        var permission =
            CreatePermission(
                "artifact.view",
                "artifact");

        var providerRole =
            CreateRole(
                "Provider Member");

        var delegatedRole =
            CreateRole(
                "Client Consultant");

        AddPermission(
            delegatedRole,
            permission);

        var membership =
            CreateMembership(
                user,
                provider,
                providerRole);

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
                    DateTime.UtcNow.AddMinutes(-1)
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
                    DateTime.UtcNow.AddMinutes(-1)
            };

        db.AddRange(
            user,
            provider,
            client,
            permission,
            providerRole,
            delegatedRole,
            membership,
            relationship,
            grant);

        await db.SaveChangesAsync();

        return new ProviderScenario(
            tenantId,
            user,
            provider,
            client,
            relationship,
            grant);
    }

    private static SecurityContextSelectionService
        CreateService(
            ArtyDbContext db)
    {
        return new SecurityContextSelectionService(
            db,
            new JwtTokenService(
                CreateConfiguration()));
    }

    private static IConfiguration
        CreateConfiguration()
    {
        var values =
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] =
                    "ArtyCompliance-Test-Key-For-Workspace-Selection-Tests-2026-Long-Enough",

                ["Jwt:Issuer"] =
                    "ArtyCompliance.Tests",

                ["Jwt:Audience"] =
                    "ArtyCompliance.Tests",

                ["Jwt:ExpirationMinutes"] =
                    "60"
            };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private static ArtyDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(
            options);
    }

    private static User CreateUser()
    {
        return new User
        {
            Id =
                Guid.NewGuid().ToString(),

            Email =
                "selection.user@example.test",

            DisplayName =
                "Selection User",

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
            Id =
                Guid.NewGuid(),

            Name =
                name,

            Slug =
                slug,

            IsActive =
                true
        };
    }

    private static Permission CreatePermission(
        string name,
        string module)
    {
        return new Permission
        {
            Id =
                Guid.NewGuid(),

            Name =
                name,

            Module =
                module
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

    private static OrganizationMembership
        CreateMembership(
            User user,
            Organization organization,
            ArtyRole role)
    {
        return new OrganizationMembership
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
    }

    private static void AddPermission(
        ArtyRole role,
        Permission permission)
    {
        role.RolePermissions.Add(
            new RolePermission
            {
                Role =
                    role,

                RoleId =
                    role.Id,

                Permission =
                    permission,

                PermissionId =
                    permission.Id
            });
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

    private sealed record ProviderScenario(
        string TenantId,
        User User,
        Organization Provider,
        Organization Client,
        OrganizationRelationship Relationship,
        ThirdPartyAccessGrant Grant);
}
