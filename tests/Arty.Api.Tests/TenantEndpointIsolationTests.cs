using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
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
