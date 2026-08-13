using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Contracts.Frameworks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkEndpointSecurityTests
{
    [Fact]
    public async Task FrameworkCreate_CrossTenant_ReturnsForbiddenBeforeValidation()
    {
        await using var factory =
            new ArtyApiFactory();

        var scenario =
            await CreateScenarioAsync(
                factory,
                "framework.manage");

        var client =
            CreateClient(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OtherOrganizationId}/frameworks",
                new CreateFrameworkRequest(
                    string.Empty,
                    string.Empty,
                    null));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        var body =
            await response.Content
                .ReadAsStringAsync();

        Assert.Contains(
            "Access to the requested organization is forbidden.",
            body);
    }

    [Fact]
    public async Task FrameworkPublish_WithoutPublishPermission_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        var scenario =
            await CreateScenarioAsync(
                factory,
                "framework.manage");

        var client =
            CreateClient(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/frameworks/{Guid.NewGuid()}/versions/{Guid.NewGuid()}/publish",
                new PublishFrameworkVersionRequest(
                    Guid.NewGuid()));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task FrameworkManage_WithViewOnlyPermission_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        var scenario =
            await CreateScenarioAsync(
                factory,
                "framework.view");

        var client =
            CreateClient(
                factory,
                scenario.Token);

        var response =
            await client.PostAsJsonAsync(
                $"/api/organizations/{scenario.OrganizationId}/frameworks",
                new CreateFrameworkRequest(
                    "TEST",
                    "Test Framework",
                    null));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static HttpClient CreateClient(
        ArtyApiFactory factory,
        string token)
    {
        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        return client;
    }

    private static async Task<Scenario>
        CreateScenarioAsync(
            ArtyApiFactory factory,
            string permissionName)
    {
        using var scope =
            factory.Services.CreateScope();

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
                    "Framework Security Test User",

                IsActive =
                    true
            };

        var organization =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Framework Organization",

                Slug =
                    $"framework-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        var otherOrganization =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Other Framework Organization",

                Slug =
                    $"framework-other-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        var permission =
            new Permission
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    permissionName,

                Module =
                    "Framework"
            };

        var role =
            new ArtyRole
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    $"Framework Test {Guid.NewGuid():N}",

                Scope =
                    "Organization"
            };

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

        db.AddRange(
            user,
            organization,
            otherOrganization,
            permission,
            role,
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
            });

        await db.SaveChangesAsync();

        var tokenService =
            scope.ServiceProvider
                .GetRequiredService<
                    IJwtTokenService>();

        var token =
            tokenService.GenerateToken(
                user,
                organization.Id);

        return new Scenario(
            token,
            organization.Id,
            otherOrganization.Id);
    }

    private sealed record Scenario(
        string Token,
        Guid OrganizationId,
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

            builder.ConfigureServices(
                services =>
                {
                    services.RemoveAll<
                        DbContextOptions<ArtyDbContext>>();

                    services.RemoveAll<
                        IDbContextOptionsConfiguration<
                            ArtyDbContext>>();

                    services.RemoveAll<
                        ArtyDbContext>();

                    services.AddDbContext<
                        ArtyDbContext>(
                        options =>
                            options.UseInMemoryDatabase(
                                _databaseName));
                });
        }
    }
}