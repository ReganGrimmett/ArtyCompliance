using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

public sealed class CurrentSecurityContextEndpointTests
{
    [Fact]
    public async Task CurrentContext_ValidDirectMember_ReturnsLiveContext()
    {
        await using var factory =
            new ArtyApiFactory();

        string token;
        Guid organizationId;
        Guid userId;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            userId =
                Guid.NewGuid();

            var user =
                new User
                {
                    Id =
                        userId.ToString(),

                    Email =
                        "current-context@example.test",

                    DisplayName =
                        "Current Context User",

                    IsActive =
                        true
                };

            var organization =
                new Organization
                {
                    Id =
                        Guid.NewGuid(),

                    Name =
                        "Current Context Organization",

                    Slug =
                        $"current-{Guid.NewGuid():N}",

                    IsActive =
                        true
                };

            organizationId =
                organization.Id;

            var permission =
                new Permission
                {
                    Id =
                        Guid.NewGuid(),

                    Name =
                        "artifact.view",

                    Module =
                        "artifact"
                };

            var role =
                new ArtyRole
                {
                    Id =
                        Guid.NewGuid(),

                    Name =
                        "Current Context Role",

                    Scope =
                        "Organization"
                };

            role.RolePermissions.Add(
                new RolePermission
                {
                    RoleId =
                        role.Id,

                    Role =
                        role,

                    PermissionId =
                        permission.Id,

                    Permission =
                        permission
                });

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
                permission,
                role,
                membership);

            await db.SaveChangesAsync();

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token =
                tokenService.GenerateToken(
                    user,
                    organization.Id);
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync(
                "/api/auth/context/current");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var current =
            await response.Content
                .ReadFromJsonAsync<
                    CurrentSecurityContextResponse>();

        Assert.NotNull(current);

        Assert.Equal(
            userId,
            current.UserId);

        Assert.Equal(
            organizationId,
            current.TargetOrganizationId);

        Assert.Equal(
            organizationId,
            current.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            current.AccessPath);

        Assert.Contains(
            "artifact.view",
            current.Permissions);
    }

    [Fact]
    public async Task CurrentContext_RemovedMembership_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        string token;

        using (var scope =
            factory.Services.CreateScope())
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
                        "revoked-context@example.test",

                    DisplayName =
                        "Revoked Context User",

                    IsActive =
                        true
                };

            var organization =
                new Organization
                {
                    Id =
                        Guid.NewGuid(),

                    Name =
                        "Revoked Context Organization",

                    Slug =
                        $"revoked-{Guid.NewGuid():N}",

                    IsActive =
                        true
                };

            var role =
                new ArtyRole
                {
                    Id =
                        Guid.NewGuid(),

                    Name =
                        "Revoked Context Role",

                    Scope =
                        "Organization"
                };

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

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<IJwtTokenService>();

            token =
                tokenService.GenerateToken(
                    user,
                    organization.Id);

            db.OrganizationMemberships.Remove(
                membership);

            await db.SaveChangesAsync();
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync(
                "/api/auth/context/current");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task CurrentContext_ValidProviderDelegation_ReturnsLiveContext()
    {
        await using var factory =
            new ArtyApiFactory();

        ProviderContextScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            scenario =
                await CreateProviderScenarioAsync(
                    scope);
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                scenario.Token);

        var response =
            await client.GetAsync(
                "/api/auth/context/current");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var current =
            await response.Content
                .ReadFromJsonAsync<
                    CurrentSecurityContextResponse>();

        Assert.NotNull(current);

        Assert.Equal(
            Guid.Parse(
                scenario.User.Id),
            current.UserId);

        Assert.Equal(
            scenario.Client.Id,
            current.TargetOrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            current.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            current.AccessPath);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            current.Designation);

        Assert.Equal(
            scenario.Grant.Id,
            current.AccessGrantId);

        Assert.Contains(
            "artifact.view",
            current.Permissions);
    }

    [Fact]
    public async Task CurrentContext_ValidExternalGrant_ReturnsLiveContext()
    {
        await using var factory =
            new ArtyApiFactory();

        ExternalContextScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            scenario =
                await CreateExternalScenarioAsync(
                    scope);
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                scenario.Token);

        var response =
            await client.GetAsync(
                "/api/auth/context/current");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var current =
            await response.Content
                .ReadFromJsonAsync<
                    CurrentSecurityContextResponse>();

        Assert.NotNull(current);

        Assert.Equal(
            scenario.Customer.Id,
            current.TargetOrganizationId);

        Assert.Null(
            current.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ExternalGrant.ToString(),
            current.AccessPath);

        Assert.Equal(
            AccessDesignation.Assessor.ToString(),
            current.Designation);

        Assert.Equal(
            scenario.Grant.Id,
            current.AccessGrantId);

        Assert.Contains(
            "assessment.view",
            current.Permissions);
    }

    [Fact]
    public async Task CurrentContext_RevokedProviderGrant_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        string token;

        using (var scope =
            factory.Services.CreateScope())
        {
            var scenario =
                await CreateProviderScenarioAsync(
                    scope);

            token =
                scenario.Token;

            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario.Grant.RevokedAtUtc =
                DateTime.UtcNow;

            await db.SaveChangesAsync();
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync(
                "/api/auth/context/current");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task CurrentContext_ExpiredExternalGrant_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        string token;

        using (var scope =
            factory.Services.CreateScope())
        {
            var scenario =
                await CreateExternalScenarioAsync(
                    scope);

            token =
                scenario.Token;

            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario.Grant.ExpiresAtUtc =
                DateTime.UtcNow.AddMinutes(-1);

            await db.SaveChangesAsync();
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync(
                "/api/auth/context/current");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static async Task<ProviderContextScenario>
        CreateProviderScenarioAsync(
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
                    "Provider Context User",

                IsActive =
                    true
            };

        var provider =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Provider Context Organization",

                Slug =
                    $"provider-context-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        var client =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Provider Context Client",

                Slug =
                    $"provider-client-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        var permission =
            new Permission
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "artifact.view",

                Module =
                    "artifact"
            };

        var providerRole =
            new ArtyRole
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Provider Member",

                Scope =
                    "Organization"
            };

        var delegatedRole =
            new ArtyRole
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Delegated Consultant",

                Scope =
                    "Organization"
            };

        delegatedRole.RolePermissions.Add(
            new RolePermission
            {
                Role =
                    delegatedRole,

                RoleId =
                    delegatedRole.Id,

                Permission =
                    permission,

                PermissionId =
                    permission.Id
            });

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

        return new ProviderContextScenario(
            selected.Token,
            user,
            provider,
            client,
            grant);
    }

    private static async Task<ExternalContextScenario>
        CreateExternalScenarioAsync(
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
                    "External Context User",

                IsActive =
                    true
            };

        var customer =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "External Context Customer",

                Slug =
                    $"external-context-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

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
            new ArtyRole
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "External Assessor",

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

                ActorOrganization =
                    null,

                OrganizationRelationshipId =
                    null,

                OrganizationRelationship =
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

        return new ExternalContextScenario(
            selected.Token,
            user,
            customer,
            grant);
    }

    private sealed record ProviderContextScenario(
        string Token,
        User User,
        Organization Provider,
        Organization Client,
        ThirdPartyAccessGrant Grant);

    private sealed record ExternalContextScenario(
        string Token,
        User User,
        Organization Customer,
        ThirdPartyAccessGrant Grant);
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
                        IDbContextOptionsConfiguration<ArtyDbContext>>();

                    services.RemoveAll<
                        ArtyDbContext>();

                    services.AddDbContext<ArtyDbContext>(
                        options =>
                            options.UseInMemoryDatabase(
                                _databaseName));
                });
        }
    }
}
