using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Security;
using Arty.Contracts.Identity;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arty.Api.Tests.Security;

public sealed class TenantEndpointIsolationTests
{
    [Fact]
    public async Task Assessments_UsingDifferentOrganization_ReturnsForbidden()
    {
        await using var factory = new ArtyApiFactory();

        Guid organizationAId;
        Guid organizationBId;
        string token;

        using (var scope = factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Tenant Test User",
                IsActive = true
            };

            var organizationA = new Organization
            {
                Name = "Organization A",
                Slug = $"organization-a-{Guid.NewGuid():N}",
                IsActive = true
            };

            var organizationB = new Organization
            {
                Name = "Organization B",
                Slug = $"organization-b-{Guid.NewGuid():N}",
                IsActive = true
            };

            var permission = new Permission
            {
                Name = "assessment.view",
                Module = "assessment"
            };

            var role = new ArtyRole
            {
                Name = "Assessment Viewer",
                Scope = "Organization"
            };

            var rolePermission = new RolePermission
            {
                Role = role,
                RoleId = role.Id,
                Permission = permission,
                PermissionId = permission.Id
            };

            role.RolePermissions.Add(rolePermission);

            var membership = new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId = organizationA.Id,
                Organization = organizationA,
                RoleId = role.Id,
                Role = role
            };

            db.AddRange(
                user,
                organizationA,
                organizationB,
                permission,
                role,
                membership);

            await db.SaveChangesAsync();

            organizationAId = organizationA.Id;
            organizationBId = organizationB.Id;

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token = tokenService.GenerateToken(
                user,
                organizationAId);
        }

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync(
            $"/api/organizations/{organizationBId}/assessments");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        var body =
            await response.Content.ReadAsStringAsync();

        Assert.Contains(
            "Access to the requested organization is forbidden.",
            body);
    }

    [Fact]
    public async Task Artifacts_UsingDifferentOrganization_ReturnsForbidden()
    {
        await using var factory = new ArtyApiFactory();

        Guid organizationAId;
        Guid organizationBId;
        string token;

        using (var scope = factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Artifact Tenant Test User",
                IsActive = true
            };

            var organizationA = new Organization
            {
                Name = "Artifact Organization A",
                Slug = $"artifact-organization-a-{Guid.NewGuid():N}",
                IsActive = true
            };

            var organizationB = new Organization
            {
                Name = "Artifact Organization B",
                Slug = $"artifact-organization-b-{Guid.NewGuid():N}",
                IsActive = true
            };

            var permission = new Permission
            {
                Name = "artifact.view",
                Module = "artifact"
            };

            var role = new ArtyRole
            {
                Name = "Artifact Viewer",
                Scope = "Organization"
            };

            role.RolePermissions.Add(
                new RolePermission
                {
                    Role = role,
                    RoleId = role.Id,
                    Permission = permission,
                    PermissionId = permission.Id
                });

            var membership = new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId = organizationA.Id,
                Organization = organizationA,
                RoleId = role.Id,
                Role = role
            };

            db.AddRange(
                user,
                organizationA,
                organizationB,
                permission,
                role,
                membership);

            await db.SaveChangesAsync();

            organizationAId = organizationA.Id;
            organizationBId = organizationB.Id;

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token = tokenService.GenerateToken(
                user,
                organizationAId);
        }

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var assessmentId = Guid.NewGuid();

        var response = await client.GetAsync(
            $"/api/organizations/{organizationBId}/assessments/{assessmentId}/artifacts");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
    [Fact]
    public async Task ArtifactVersions_UsingDifferentOrganization_ReturnsForbidden()
    {
        await using var factory = new ArtyApiFactory();

        Guid organizationAId;
        Guid organizationBId;
        string token;

        using (var scope = factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Artifact Version Tenant Test User",
                IsActive = true
            };

            var organizationA = new Organization
            {
                Name = "Version Organization A",
                Slug = $"version-organization-a-{Guid.NewGuid():N}",
                IsActive = true
            };

            var organizationB = new Organization
            {
                Name = "Version Organization B",
                Slug = $"version-organization-b-{Guid.NewGuid():N}",
                IsActive = true
            };

            var permission = new Permission
            {
                Name = "artifact.view",
                Module = "artifact"
            };

            var role = new ArtyRole
            {
                Name = "Artifact Version Viewer",
                Scope = "Organization"
            };

            role.RolePermissions.Add(
                new RolePermission
                {
                    Role = role,
                    RoleId = role.Id,
                    Permission = permission,
                    PermissionId = permission.Id
                });

            var membership = new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId = organizationA.Id,
                Organization = organizationA,
                RoleId = role.Id,
                Role = role
            };

            db.AddRange(
                user,
                organizationA,
                organizationB,
                permission,
                role,
                membership);

            await db.SaveChangesAsync();

            organizationAId = organizationA.Id;
            organizationBId = organizationB.Id;

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token = tokenService.GenerateToken(
                user,
                organizationAId);
        }

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var assessmentId = Guid.NewGuid();
        var artifactId = Guid.NewGuid();

        var response = await client.GetAsync(
            $"/api/organizations/{organizationBId}/assessments/{assessmentId}/artifacts/{artifactId}/versions");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
    [Fact]
    public async Task OrganizationById_UsingDifferentOrganization_ReturnsNotFound()
    {
        await using var factory = new ArtyApiFactory();

        Guid organizationAId;
        Guid organizationBId;
        string token;

        using (var scope = factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Organization Boundary Test User",
                IsActive = true
            };

            var organizationA = new Organization
            {
                Name = "Boundary Organization A",
                Slug = $"boundary-organization-a-{Guid.NewGuid():N}",
                IsActive = true
            };

            var organizationB = new Organization
            {
                Name = "Boundary Organization B",
                Slug = $"boundary-organization-b-{Guid.NewGuid():N}",
                IsActive = true
            };

            var permission = new Permission
            {
                Name = "organization.view",
                Module = "organization"
            };

            var role = new ArtyRole
            {
                Name = "Organization Viewer",
                Scope = "Organization"
            };

            role.RolePermissions.Add(
                new RolePermission
                {
                    Role = role,
                    RoleId = role.Id,
                    Permission = permission,
                    PermissionId = permission.Id
                });

            var membership = new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId = organizationA.Id,
                Organization = organizationA,
                RoleId = role.Id,
                Role = role
            };

            db.AddRange(
                user,
                organizationA,
                organizationB,
                permission,
                role,
                membership);

            await db.SaveChangesAsync();

            organizationAId = organizationA.Id;
            organizationBId = organizationB.Id;

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token = tokenService.GenerateToken(
                user,
                organizationAId);
        }

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync(
            $"/api/organizations/{organizationBId}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }
    [Fact]
    public async Task Organizations_ReturnsOnlyActiveOrganization()
    {
        await using var factory = new ArtyApiFactory();

        Guid organizationAId;
        Guid organizationBId;
        string token;

        using (var scope = factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Organization List Test User",
                IsActive = true
            };

            var organizationA = new Organization
            {
                Name = "List Organization A",
                Slug = $"list-organization-a-{Guid.NewGuid():N}",
                IsActive = true
            };

            var organizationB = new Organization
            {
                Name = "List Organization B",
                Slug = $"list-organization-b-{Guid.NewGuid():N}",
                IsActive = true
            };

            var permission = new Permission
            {
                Name = "organization.view",
                Module = "organization"
            };

            var role = new ArtyRole
            {
                Name = "Organization List Viewer",
                Scope = "Organization"
            };

            role.RolePermissions.Add(
                new RolePermission
                {
                    Role = role,
                    RoleId = role.Id,
                    Permission = permission,
                    PermissionId = permission.Id
                });

            db.AddRange(
                user,
                organizationA,
                organizationB,
                permission,
                role,
                new OrganizationMembership
                {
                    UserId = user.Id,
                    User = user,
                    OrganizationId = organizationA.Id,
                    Organization = organizationA,
                    RoleId = role.Id,
                    Role = role
                });

            await db.SaveChangesAsync();

            organizationAId = organizationA.Id;
            organizationBId = organizationB.Id;

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token = tokenService.GenerateToken(
                user,
                organizationAId);
        }

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync("/api/organizations");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        using var json =
            JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

        var organizations =
            json.RootElement
                .EnumerateArray()
                .ToList();

        Assert.Single(organizations);

        Assert.Equal(
            organizationAId,
            organizations[0]
                .GetProperty("id")
                .GetGuid());

        Assert.DoesNotContain(
            organizations,
            x =>
                x.GetProperty("id").GetGuid() ==
                organizationBId);
    }

    [Fact]
    public async Task TenantHealth_UsingDifferentOrganization_ReturnsForbidden()
    {
        await using var factory = new ArtyApiFactory();

        Guid organizationAId;
        Guid organizationBId;
        string token;

        using (var scope = factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Tenant Health Test User",
                IsActive = true
            };

            var organizationA = new Organization
            {
                Name = "Health Organization A",
                Slug = $"health-organization-a-{Guid.NewGuid():N}",
                IsActive = true
            };

            var organizationB = new Organization
            {
                Name = "Health Organization B",
                Slug = $"health-organization-b-{Guid.NewGuid():N}",
                IsActive = true
            };

            var permission = new Permission
            {
                Name = "organization.manage",
                Module = "organization"
            };

            var role = new ArtyRole
            {
                Name = "Organization Manager",
                Scope = "Organization"
            };

            role.RolePermissions.Add(
                new RolePermission
                {
                    Role = role,
                    RoleId = role.Id,
                    Permission = permission,
                    PermissionId = permission.Id
                });

            db.AddRange(
                user,
                organizationA,
                organizationB,
                permission,
                role,
                new OrganizationMembership
                {
                    UserId = user.Id,
                    User = user,
                    OrganizationId = organizationA.Id,
                    Organization = organizationA,
                    RoleId = role.Id,
                    Role = role
                });

            await db.SaveChangesAsync();

            organizationAId = organizationA.Id;
            organizationBId = organizationB.Id;

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token = tokenService.GenerateToken(
                user,
                organizationAId);
        }

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await client.GetAsync(
            $"/api/organizations/{organizationBId}/tenant-health");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
    [Fact]
    public async Task ProviderDelegatedContext_UsingDifferentOrganization_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        string token;
        Guid differentOrganizationId;

        using (var scope =
            factory.Services.CreateScope())
        {
            var scenario =
                await CreateProviderDelegatedTokenAsync(
                    scope);

            token =
                scenario.Token;

            differentOrganizationId =
                scenario.OtherOrganizationId;
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync(
                $"/api/organizations/{differentOrganizationId}/assessments");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task ExternalGrantContext_UsingDifferentOrganization_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        string token;
        Guid differentOrganizationId;

        using (var scope =
            factory.Services.CreateScope())
        {
            var scenario =
                await CreateExternalGrantTokenAsync(
                    scope);

            token =
                scenario.Token;

            differentOrganizationId =
                scenario.OtherOrganizationId;
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync(
                $"/api/organizations/{differentOrganizationId}/assessments");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static async Task<ScopedContextScenario>
        CreateProviderDelegatedTokenAsync(
            IServiceScope scope)
    {
        var db =
            scope.ServiceProvider
                .GetRequiredService<ArtyDbContext>();

        var user =
            new User
            {
                Id =
                    Guid.NewGuid().ToString(),

                Email =
                    $"{Guid.NewGuid():N}@example.test",

                DisplayName =
                    "Cross Tenant Provider User",

                IsActive =
                    true
            };

        var provider =
            CreateOrganizationForContext(
                "Cross Tenant Provider");

        var client =
            CreateOrganizationForContext(
                "Cross Tenant Client");

        var other =
            CreateOrganizationForContext(
                "Cross Tenant Other");

        var permission =
            new Permission
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "assessment.view",

                Module =
                    "assessment"
            };

        var providerRole =
            CreateRoleForContext(
                "Provider Member");

        var delegatedRole =
            CreateRoleForContext(
                "Delegated Assessment Viewer");

        AddPermissionForContext(
            delegatedRole,
            permission);

        var membership =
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
            other,
            permission,
            providerRole,
            delegatedRole,
            membership,
            relationship,
            grant);

        await db.SaveChangesAsync();

        var selector =
            scope.ServiceProvider
                .GetRequiredService<
                    ISecurityContextSelectionService>();

        var selected =
            await selector.SelectWorkspaceAsync(
                user.Id,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        grant.Id
                });

        Assert.NotNull(selected);

        return new ScopedContextScenario(
            selected.Token,
            client.Id,
            other.Id);
    }

    private static async Task<ScopedContextScenario>
        CreateExternalGrantTokenAsync(
            IServiceScope scope)
    {
        var db =
            scope.ServiceProvider
                .GetRequiredService<ArtyDbContext>();

        var user =
            new User
            {
                Id =
                    Guid.NewGuid().ToString(),

                Email =
                    $"{Guid.NewGuid():N}@example.test",

                DisplayName =
                    "Cross Tenant External User",

                IsActive =
                    true
            };

        var customer =
            CreateOrganizationForContext(
                "External Customer");

        var other =
            CreateOrganizationForContext(
                "External Other");

        var permission =
            new Permission
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "assessment.view",

                Module =
                    "assessment"
            };

        var role =
            CreateRoleForContext(
                "External Assessment Viewer");

        AddPermissionForContext(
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

                ActorOrganizationId =
                    null,

                OrganizationRelationshipId =
                    null,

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
                    DateTime.UtcNow.AddMinutes(-5)
            };

        db.AddRange(
            user,
            customer,
            other,
            permission,
            role,
            grant);

        await db.SaveChangesAsync();

        var selector =
            scope.ServiceProvider
                .GetRequiredService<
                    ISecurityContextSelectionService>();

        var selected =
            await selector.SelectWorkspaceAsync(
                user.Id,
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        customer.Id,

                    AccessPath =
                        AccessPath.ExternalGrant.ToString(),

                    AccessGrantId =
                        grant.Id
                });

        Assert.NotNull(selected);

        return new ScopedContextScenario(
            selected.Token,
            customer.Id,
            other.Id);
    }

    private static Organization
        CreateOrganizationForContext(
            string name)
    {
        return new Organization
        {
            Id =
                Guid.NewGuid(),

            Name =
                name,

            Slug =
                $"context-{Guid.NewGuid():N}",

            IsActive =
                true
        };
    }

    private static ArtyRole
        CreateRoleForContext(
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

    private static void AddPermissionForContext(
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

    private sealed record ScopedContextScenario(
        string Token,
        Guid TargetOrganizationId,
        Guid OtherOrganizationId);
    private sealed class ArtyApiFactory
        : WebApplicationFactory<Program>
    {
        private readonly string _databaseName =
            Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(
            IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(
                (_, configuration) =>
                {
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["Jwt:Key"] =
                                "ARTY_TEST_ONLY_KEY_0123456789_ABCDEFGHIJKLMNOPQRSTUVWXYZ",

                            ["Jwt:Issuer"] =
                                "ArtyCompliance",

                            ["Jwt:Audience"] =
                                "ArtyUsers",

                            ["Jwt:ExpirationMinutes"] =
                                "60",

                            ["ConnectionStrings:DefaultConnection"] =
                                "Host=localhost;Database=arty_test"
                        });
                });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<
                    DbContextOptions<ArtyDbContext>>();

                services.RemoveAll<
                    IDbContextOptionsConfiguration<ArtyDbContext>>();

                services.RemoveAll<ArtyDbContext>();

                services.AddDbContext<ArtyDbContext>(
                    options =>
                        options.UseInMemoryDatabase(
                            _databaseName));
            });
        }
    }
}
