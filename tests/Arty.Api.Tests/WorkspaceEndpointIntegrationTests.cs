using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Contracts.Identity;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Arty.Api.Tests.Security;

public sealed class WorkspaceEndpointIntegrationTests
{
    private const string EntraBearer =
        "EntraBearer";

    [Fact]
    public async Task Workspaces_WithoutEntraAuthentication_ReturnsUnauthorized()
    {
        await using var factory =
            new ArtyApiFactory();

        var client =
            factory.CreateClient();

        var response =
            await client.GetAsync(
                "/api/auth/entra/workspaces");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Workspaces_ReturnsDirectAndProviderDelegatedContexts()
    {
        await using var factory =
            new ArtyApiFactory();

        var tenantId =
            Guid.NewGuid().ToString("D");

        ProviderScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario =
                await CreateProviderScenarioAsync(
                    db,
                    tenantId);
        }

        var client =
            CreateEntraClient(
                factory,
                scenario.User.Id,
                tenantId);

        var response =
            await client.GetAsync(
                "/api/auth/entra/workspaces");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var workspaces =
            await response.Content
                .ReadFromJsonAsync<
                    List<WorkspaceContextResponse>>();

        Assert.NotNull(workspaces);

        Assert.Equal(
            2,
            workspaces.Count);

        var direct =
            Assert.Single(
                workspaces,
                x =>
                    x.AccessPath ==
                    AccessPath.DirectMember.ToString());

        Assert.Equal(
            scenario.Provider.Id,
            direct.TargetOrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            direct.ActorOrganizationId);

        Assert.Null(
            direct.AccessGrantId);

        var delegated =
            Assert.Single(
                workspaces,
                x =>
                    x.AccessPath ==
                    AccessPath.ProviderDelegated.ToString());

        Assert.Equal(
            scenario.Client.Id,
            delegated.TargetOrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            delegated.ActorOrganizationId);

        Assert.Equal(
            scenario.Grant.Id,
            delegated.AccessGrantId);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            delegated.Designation);
    }

    [Fact]
    public async Task SelectWorkspace_DirectMember_ReturnsArtySecurityContext()
    {
        await using var factory =
            new ArtyApiFactory();

        var tenantId =
            Guid.NewGuid().ToString("D");

        ProviderScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario =
                await CreateProviderScenarioAsync(
                    db,
                    tenantId);
        }

        var client =
            CreateEntraClient(
                factory,
                scenario.User.Id,
                tenantId);

        var response =
            await client.PostAsJsonAsync(
                "/api/auth/entra/context/workspace",
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Provider.Id,

                    AccessPath =
                        AccessPath.DirectMember.ToString()
                });

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var context =
            await response.Content
                .ReadFromJsonAsync<
                    SecurityContextResponse>();

        Assert.NotNull(context);

        Assert.Equal(
            scenario.Provider.Id,
            context.OrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            context.TargetOrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            context.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            context.AccessPath);

        Assert.Null(
            context.AccessGrantId);

        Assert.False(
            string.IsNullOrWhiteSpace(
                context.Token));
    }

    [Fact]
    public async Task SelectWorkspace_ProviderDelegated_ReturnsArtySecurityContext()
    {
        await using var factory =
            new ArtyApiFactory();

        var tenantId =
            Guid.NewGuid().ToString("D");

        ProviderScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario =
                await CreateProviderScenarioAsync(
                    db,
                    tenantId);
        }

        var client =
            CreateEntraClient(
                factory,
                scenario.User.Id,
                tenantId);

        var response =
            await client.PostAsJsonAsync(
                "/api/auth/entra/context/workspace",
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var context =
            await response.Content
                .ReadFromJsonAsync<
                    SecurityContextResponse>();

        Assert.NotNull(context);

        Assert.Equal(
            scenario.Client.Id,
            context.OrganizationId);

        Assert.Equal(
            scenario.Client.Id,
            context.TargetOrganizationId);

        Assert.Equal(
            scenario.Provider.Id,
            context.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            context.AccessPath);

        Assert.Equal(
            AccessDesignation.Consultant.ToString(),
            context.Designation);

        Assert.Equal(
            scenario.Grant.Id,
            context.AccessGrantId);

        Assert.Contains(
            "artifact.view",
            context.Permissions);

        Assert.False(
            string.IsNullOrWhiteSpace(
                context.Token));
    }

    [Fact]
    public async Task SelectWorkspace_ExternalGrant_ReturnsArtySecurityContext()
    {
        await using var factory =
            new ArtyApiFactory();

        var tenantId =
            Guid.NewGuid().ToString("D");

        ExternalScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario =
                await CreateExternalScenarioAsync(
                    db);
        }

        var client =
            CreateEntraClient(
                factory,
                scenario.User.Id,
                tenantId);

        var response =
            await client.PostAsJsonAsync(
                "/api/auth/entra/context/workspace",
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Customer.Id,

                    AccessPath =
                        AccessPath.ExternalGrant.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var context =
            await response.Content
                .ReadFromJsonAsync<
                    SecurityContextResponse>();

        Assert.NotNull(context);

        Assert.Equal(
            scenario.Customer.Id,
            context.TargetOrganizationId);

        Assert.Null(
            context.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ExternalGrant.ToString(),
            context.AccessPath);

        Assert.Equal(
            AccessDesignation.Assessor.ToString(),
            context.Designation);

        Assert.Equal(
            scenario.Grant.Id,
            context.AccessGrantId);

        Assert.Contains(
            "assessment.view",
            context.Permissions);

        Assert.False(
            string.IsNullOrWhiteSpace(
                context.Token));
    }

    [Fact]
    public async Task SelectWorkspace_ExternalGrantWithWrongGrantId_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        var tenantId =
            Guid.NewGuid().ToString("D");

        ExternalScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario =
                await CreateExternalScenarioAsync(
                    db);
        }

        var client =
            CreateEntraClient(
                factory,
                scenario.User.Id,
                tenantId);

        var response =
            await client.PostAsJsonAsync(
                "/api/auth/entra/context/workspace",
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Customer.Id,

                    AccessPath =
                        AccessPath.ExternalGrant.ToString(),

                    AccessGrantId =
                        Guid.NewGuid()
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
    [Fact]
    public async Task SelectWorkspace_RevokedProviderGrant_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        var tenantId =
            Guid.NewGuid().ToString("D");

        ProviderScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario =
                await CreateProviderScenarioAsync(
                    db,
                    tenantId);

            scenario.Grant.RevokedAtUtc =
                DateTime.UtcNow;

            await db.SaveChangesAsync();
        }

        var client =
            CreateEntraClient(
                factory,
                scenario.User.Id,
                tenantId);

        var response =
            await client.PostAsJsonAsync(
                "/api/auth/entra/context/workspace",
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task SelectWorkspace_WrongProviderEntraTenant_ReturnsForbidden()
    {
        await using var factory =
            new ArtyApiFactory();

        var providerTenantId =
            Guid.NewGuid().ToString("D");

        ProviderScenario scenario;

        using (var scope =
            factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<ArtyDbContext>();

            scenario =
                await CreateProviderScenarioAsync(
                    db,
                    providerTenantId);
        }

        var client =
            CreateEntraClient(
                factory,
                scenario.User.Id,
                Guid.NewGuid().ToString("D"));

        var response =
            await client.PostAsJsonAsync(
                "/api/auth/entra/context/workspace",
                new SelectWorkspaceContextRequest
                {
                    TargetOrganizationId =
                        scenario.Client.Id,

                    AccessPath =
                        AccessPath.ProviderDelegated.ToString(),

                    AccessGrantId =
                        scenario.Grant.Id
                });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static HttpClient CreateEntraClient(
        ArtyApiFactory factory,
        string userId,
        string tenantId)
    {
        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Add(
            TestEntraAuthenticationHandler.UserIdHeader,
            userId);

        client.DefaultRequestHeaders.Add(
            TestEntraAuthenticationHandler.TenantIdHeader,
            tenantId);

        return client;
    }

    private static async Task<ProviderScenario>
        CreateProviderScenarioAsync(
            ArtyDbContext db,
            string tenantId)
    {
        var user =
            CreateUser(
                "Provider User");

        var provider =
            CreateOrganization(
                "Provider Organization",
                $"provider-{Guid.NewGuid():N}");

        var client =
            CreateOrganization(
                "Client Organization",
                $"client-{Guid.NewGuid():N}");

        var artifactView =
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
            CreateRole(
                "Provider Member");

        var clientRole =
            CreateRole(
                "Client Consultant");

        AddPermission(
            clientRole,
            artifactView);

        var identityProvider =
            new OrganizationIdentityProvider
            {
                OrganizationId =
                    provider.Id,

                Organization =
                    provider,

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
            };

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
                    clientRole.Id,

                Role =
                    clientRole,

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
            artifactView,
            providerRole,
            clientRole,
            identityProvider,
            membership,
            relationship,
            grant);

        await db.SaveChangesAsync();

        return new ProviderScenario(
            user,
            provider,
            client,
            grant);
    }

    private static async Task<ExternalScenario>
        CreateExternalScenarioAsync(
            ArtyDbContext db)
    {
        var user =
            CreateUser(
                "External Assessor");

        var customer =
            CreateOrganization(
                "Assessment Customer",
                $"assessment-customer-{Guid.NewGuid():N}");

        var assessmentView =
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
            CreateRole(
                "External Assessor");

        AddPermission(
            role,
            assessmentView);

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
                    DateTime.UtcNow.AddMinutes(-1)
            };

        db.AddRange(
            user,
            customer,
            assessmentView,
            role,
            grant);

        await db.SaveChangesAsync();

        return new ExternalScenario(
            user,
            customer,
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

    private sealed record ProviderScenario(
        User User,
        Organization Provider,
        Organization Client,
        ThirdPartyAccessGrant Grant);

    private sealed record ExternalScenario(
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

                    /*
                     * Remove the production authentication-scheme
                     * registrations for this HTTP test host, then
                     * register a deterministic handler under the
                     * exact scheme name required by the endpoints.
                     */
                    services.RemoveAll<
                        IConfigureOptions<AuthenticationOptions>>();

                    services
                        .AddAuthentication(
                            options =>
                            {
                                options.DefaultAuthenticateScheme =
                                    EntraBearer;

                                options.DefaultChallengeScheme =
                                    EntraBearer;
                            })
                        .AddScheme<
                            AuthenticationSchemeOptions,
                            TestEntraAuthenticationHandler>(
                                EntraBearer,
                                _ =>
                                {
                                });
                });
        }
    }

    private sealed class TestEntraAuthenticationHandler
        : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string UserIdHeader =
            "X-Arty-Test-UserId";

        public const string TenantIdHeader =
            "X-Arty-Test-TenantId";

        public TestEntraAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(
                options,
                logger,
                encoder)
        {
        }

        protected override Task<AuthenticateResult>
            HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(
                    UserIdHeader,
                    out var userId) ||
                string.IsNullOrWhiteSpace(
                    userId.ToString()) ||
                !Request.Headers.TryGetValue(
                    TenantIdHeader,
                    out var tenantId) ||
                string.IsNullOrWhiteSpace(
                    tenantId.ToString()))
            {
                return Task.FromResult(
                    AuthenticateResult.NoResult());
            }

            var claims =
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        userId.ToString()),

                    new Claim(
                        "tid",
                        tenantId.ToString())
                };

            var identity =
                new ClaimsIdentity(
                    claims,
                    Scheme.Name);

            var principal =
                new ClaimsPrincipal(
                    identity);

            var ticket =
                new AuthenticationTicket(
                    principal,
                    Scheme.Name);

            return Task.FromResult(
                AuthenticateResult.Success(
                    ticket));
        }
    }
}
