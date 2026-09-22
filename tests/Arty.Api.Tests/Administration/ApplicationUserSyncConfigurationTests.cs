using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Administration;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Administration;

public sealed class ApplicationUserSyncConfigurationTests
{
    [Fact]
    public async Task Returns_friendly_target_scoped_configuration_choices()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        var result =
            await fixture.Service.GetAsync(
                fixture.TargetRequest);

        Assert.Equal(
            fixture.EnterpriseApplicationId,
            result.EnterpriseApplicationId);
        Assert.Equal(
            "Arty enterprise application",
            result.EnterpriseApplicationName);
        Assert.Single(result.Authorities);
        Assert.Equal(
            "Microsoft Entra ID",
            result.Authorities[0].DisplayName);
        Assert.Contains(
            result.Connections,
            value =>
                value.DisplayName.Contains(
                    "graph",
                    StringComparison.OrdinalIgnoreCase) &&
                value.DisplayName.Contains(
                    "Commercial",
                    StringComparison.Ordinal));
        Assert.Contains(
            result.Roles,
            value =>
                value.RoleId ==
                fixture.AdministratorRole.Id);
        Assert.DoesNotContain(
            fixture.DirectoryTenantId.ToString("D"),
            string.Join(
                "|",
                result.Connections.Select(
                    value => value.DisplayName)));
    }

    [Fact]
    public async Task Requires_users_manage_before_catalog_access()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        fixture.Current.Value =
            fixture.Current.Value! with
            {
                Permissions =
                    new HashSet<string>(
                        new[]
                        {
                            ArtyPermissions.Users.View
                        },
                        StringComparer.Ordinal)
            };

        var exception =
            await Assert.ThrowsAsync<
                ApplicationUserDirectoryException>(
                () =>
                    fixture.Service.GetAsync(
                        fixture.TargetRequest));

        Assert.Equal(
            403,
            exception.StatusCode);
        Assert.Equal(
            0,
            fixture.Catalog.Calls);
    }

    [Fact]
    public async Task Invalid_enterprise_application_configuration_fails_closed()
    {
        await using var fixture =
            await Fixture.CreateAsync(
                enterpriseApplicationText:
                    "not-a-guid");

        var exception =
            await Assert.ThrowsAsync<
                ApplicationUserDirectoryException>(
                () =>
                    fixture.Service.GetAsync(
                        fixture.TargetRequest));

        Assert.Equal(
            409,
            exception.StatusCode);
        Assert.Contains(
            "enterprise_application_unavailable",
            exception.Code,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Disabled_and_invalid_authorities_are_not_offered()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        fixture.Db.OrganizationIdentityProviders.AddRange(
            new OrganizationIdentityProvider
            {
                Organization =
                    fixture.TargetOrganization,
                OrganizationId =
                    fixture.TargetOrganization.Id,
                ProviderType =
                    IdentityProviderType.MicrosoftEntra,
                ExternalTenantId =
                    Guid.NewGuid().ToString("D"),
                Issuer =
                    "https://login.microsoftonline.com/disabled/v2.0",
                IsEnabled =
                    false
            },
            new OrganizationIdentityProvider
            {
                Organization =
                    fixture.TargetOrganization,
                OrganizationId =
                    fixture.TargetOrganization.Id,
                ProviderType =
                    IdentityProviderType.MicrosoftEntra,
                ExternalTenantId =
                    "invalid-tenant",
                Issuer =
                    "https://login.microsoftonline.com/invalid/v2.0",
                IsEnabled =
                    true
            });

        await fixture.Db.SaveChangesAsync();

        var result =
            await fixture.Service.GetAsync(
                fixture.TargetRequest);

        Assert.Single(
            result.Authorities);
    }

    [Fact]
    public async Task Connections_for_another_directory_tenant_are_not_offered()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        fixture.Catalog.Items =
            fixture.Catalog.Items
                .Concat(
                    new[]
                    {
                        new ApplicationUserSyncConnectionCatalogItem(
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            "foreign-graph",
                            1,
                            "Commercial",
                            Guid.NewGuid())
                    })
                .ToArray();

        var result =
            await fixture.Service.GetAsync(
                fixture.TargetRequest);

        Assert.Single(
            result.Connections);
        Assert.DoesNotContain(
            result.Connections,
            value =>
                value.DisplayName.Contains(
                    "foreign",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Initial_role_choices_cannot_exceed_effective_target_permissions()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        var elevated =
            await fixture.AddAssignedRoleAsync(
                "Elevated role",
                ArtyPermissions.Users.View,
                ArtyPermissions.Users.Manage,
                ArtyPermissions.Work.View);

        fixture.Current.Value =
            fixture.Current.Value! with
            {
                Permissions =
                    new HashSet<string>(
                        new[]
                        {
                            ArtyPermissions.Users.View,
                            ArtyPermissions.Users.Manage
                        },
                        StringComparer.Ordinal)
            };

        var result =
            await fixture.Service.GetAsync(
                fixture.TargetRequest);

        Assert.DoesNotContain(
            result.Roles,
            value =>
                value.RoleId ==
                elevated.Id);
    }

    [Fact]
    public async Task Delegated_actor_membership_is_an_additional_role_ceiling()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        var elevated =
            await fixture.AddAssignedRoleAsync(
                "Target elevated role",
                ArtyPermissions.Users.View,
                ArtyPermissions.Users.Manage,
                ArtyPermissions.Work.View);

        var actorOrganization =
            new Organization
            {
                Name =
                    "Provider",
                Slug =
                    "provider-" +
                    Guid.NewGuid().ToString("N")[..8]
            };

        var actorRole =
            new ArtyRole
            {
                Name =
                    "Provider user administrator",
                Scope =
                    "Organization"
            };

        fixture.Db.AddRange(
            actorOrganization,
            actorRole,
            new OrganizationMembership
            {
                User =
                    fixture.Actor,
                UserId =
                    fixture.Actor.Id,
                Organization =
                    actorOrganization,
                OrganizationId =
                    actorOrganization.Id,
                Role =
                    actorRole,
                RoleId =
                    actorRole.Id
            });

        fixture.AddPermission(
            actorRole,
            ArtyPermissions.Users.View);
        fixture.AddPermission(
            actorRole,
            ArtyPermissions.Users.Manage);

        await fixture.Db.SaveChangesAsync();

        fixture.Current.Value =
            new ActiveSecurityContext(
                Guid.Parse(
                    fixture.Actor.Id),
                fixture.TargetOrganization.Id,
                actorOrganization.Id,
                null,
                AccessPath.ProviderDelegated,
                null,
                Guid.NewGuid(),
                new HashSet<string>(
                    new[]
                    {
                        ArtyPermissions.Users.View,
                        ArtyPermissions.Users.Manage,
                        ArtyPermissions.Work.View
                    },
                    StringComparer.Ordinal));

        var result =
            await fixture.Service.GetAsync(
                fixture.TargetRequest);

        Assert.DoesNotContain(
            result.Roles,
            value =>
                value.RoleId ==
                elevated.Id);
    }

    [Fact]
    public async Task Authority_is_rechecked_after_cross_database_catalog_read()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        fixture.Catalog.OnRead =
            () =>
                fixture.Current.Value =
                    null;

        var exception =
            await Assert.ThrowsAsync<
                ApplicationUserDirectoryException>(
                () =>
                    fixture.Service.GetAsync(
                        fixture.TargetRequest));

        Assert.Equal(
            403,
            exception.StatusCode);
        Assert.Equal(
            1,
            fixture.Catalog.Calls);
    }

    [Fact]
    public void Options_endpoint_requires_both_application_user_permissions()
    {
        var builder =
            WebApplication.CreateBuilder();

        builder.Services
            .AddScoped<
                ApplicationUserSyncConfigurationService>(
                _ => null!);

        using var app =
            builder.Build();

        app.MapApplicationUserSyncConfigurationEndpoints();

        var endpoint =
            Assert.Single(
                ((IEndpointRouteBuilder)app)
                    .DataSources
                    .SelectMany(
                        value => value.Endpoints));

        var authorization =
            endpoint.Metadata
                .OfType<IAuthorizeData>()
                .ToArray();

        Assert.Contains(
            authorization,
            value =>
                value.Policy ==
                ArtyPermissions.Users.View);
        Assert.Contains(
            authorization,
            value =>
                value.Policy ==
                ArtyPermissions.Users.Manage);
    }

    [Fact]
    public void Public_options_expose_no_secret_or_fingerprint_fields_and_catalog_requires_assignment_permissions()
    {
        var names =
            typeof(
                    ApplicationUserSyncConfigurationOptionsResult)
                .GetProperties()
                .Select(
                    value => value.Name)
                .Concat(
                    typeof(
                            ApplicationUserSyncConnectionOption)
                        .GetProperties()
                        .Select(
                            value => value.Name))
                .ToArray();

        foreach (var prohibited in
                 new[]
                 {
                     "Secret",
                     "Credential",
                     "Fingerprint",
                     "Token"
                 })
        {
            Assert.DoesNotContain(
                names,
                value =>
                    value.Contains(
                        prohibited,
                        StringComparison.OrdinalIgnoreCase));
        }

        Assert.Equal(
            new[]
            {
                "Application.Read.All",
                "GroupMember.Read.All",
                "User.Read.All"
            },
            ApplicationUserSyncConfigurationCatalog
                .RequiredGraphPermissions
                .OrderBy(
                    value => value,
                    StringComparer.Ordinal)
                .ToArray());
    }

    private sealed class Current
        : ICurrentSecurityContext
    {
        public ActiveSecurityContext? Value
        {
            get;
            set;
        }

        public Task<ActiveSecurityContext?> GetCurrentAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                Value);
    }

    private sealed class Catalog
        : IApplicationUserSyncConfigurationCatalog
    {
        public IReadOnlyList<
            ApplicationUserSyncConnectionCatalogItem> Items
        {
            get;
            set;
        } =
            Array.Empty<
                ApplicationUserSyncConnectionCatalogItem>();

        public Action? OnRead
        {
            get;
            set;
        }

        public int Calls
        {
            get;
            private set;
        }

        public Task<
            IReadOnlyList<
                ApplicationUserSyncConnectionCatalogItem>>
            ListConnectionsAsync(
                Guid targetOrganizationId,
                CancellationToken cancellationToken = default)
        {
            Calls++;
            OnRead?.Invoke();

            return Task.FromResult(
                Items);
        }
    }

    private sealed class Fixture
        : IAsyncDisposable
    {
        public ArtyDbContext Db
        {
            get;
        }

        public Organization TargetOrganization
        {
            get;
        } =
            new()
            {
                Name =
                    "Target organization",
                Slug =
                    "sync-options-target"
            };

        public User Actor
        {
            get;
        } =
            new()
            {
                Id =
                    Guid.NewGuid().ToString(),
                DisplayName =
                    "Administrator"
            };

        public ArtyRole AdministratorRole
        {
            get;
        } =
            new()
            {
                Name =
                    "User administrator",
                Description =
                    "Manages application users.",
                Scope =
                    "Organization"
            };

        public Guid DirectoryTenantId
        {
            get;
        } =
            Guid.NewGuid();

        public Guid EnterpriseApplicationId
        {
            get;
        }

        public OrganizationIdentityProvider Provider
        {
            get;
        }

        public ApplicationUserDirectoryTarget TargetRequest =>
            new(
                "Organization",
                TargetOrganization.Id);

        public Current Current
        {
            get;
        } =
            new();

        public Catalog Catalog
        {
            get;
        } =
            new();

        public ApplicationUserSyncConfigurationService Service
        {
            get;
        }

        private Fixture(
            string? enterpriseApplicationText)
        {
            Db =
                new ArtyDbContext(
                    new DbContextOptionsBuilder<
                            ArtyDbContext>()
                        .UseInMemoryDatabase(
                            Guid.NewGuid()
                                .ToString())
                        .Options);

            EnterpriseApplicationId =
                Guid.TryParse(
                    enterpriseApplicationText,
                    out var parsed)
                    ? parsed
                    : Guid.NewGuid();

            Provider =
                new OrganizationIdentityProvider
                {
                    Organization =
                        TargetOrganization,
                    OrganizationId =
                        TargetOrganization.Id,
                    ProviderType =
                        IdentityProviderType.MicrosoftEntra,
                    ExternalTenantId =
                        DirectoryTenantId.ToString("D"),
                    Issuer =
                        $"https://login.microsoftonline.com/{DirectoryTenantId:D}/v2.0",
                    IsEnabled =
                        true
                };

            Db.AddRange(
                TargetOrganization,
                Actor,
                AdministratorRole,
                Provider,
                new OrganizationMembership
                {
                    User =
                        Actor,
                    UserId =
                        Actor.Id,
                    Organization =
                        TargetOrganization,
                    OrganizationId =
                        TargetOrganization.Id,
                    Role =
                        AdministratorRole,
                    RoleId =
                        AdministratorRole.Id
                });

            AddPermission(
                AdministratorRole,
                ArtyPermissions.Users.View);
            AddPermission(
                AdministratorRole,
                ArtyPermissions.Users.Manage);

            Current.Value =
                new ActiveSecurityContext(
                    Guid.Parse(
                        Actor.Id),
                    TargetOrganization.Id,
                    TargetOrganization.Id,
                    null,
                    AccessPath.DirectMember,
                    null,
                    null,
                    new HashSet<string>(
                        new[]
                        {
                            ArtyPermissions.Users.View,
                            ArtyPermissions.Users.Manage
                        },
                        StringComparer.Ordinal));

            Catalog.Items =
                new[]
                {
                    new ApplicationUserSyncConnectionCatalogItem(
                        Guid.NewGuid(),
                        Guid.NewGuid(),
                        "graph",
                        3,
                        "Commercial",
                        DirectoryTenantId)
                };

            var configuration =
                new ConfigurationBuilder()
                    .AddInMemoryCollection(
                        new Dictionary<
                            string,
                            string?>
                        {
                            ["Entra:ClientId"] =
                                enterpriseApplicationText ??
                                EnterpriseApplicationId
                                    .ToString("D")
                        })
                    .Build();

            var directory =
                new ApplicationUserDirectoryService(
                    Db,
                    Current);

            Service =
                new ApplicationUserSyncConfigurationService(
                    Db,
                    directory,
                    Catalog,
                    configuration);
        }

        public static async Task<Fixture> CreateAsync(
            string? enterpriseApplicationText = null)
        {
            var fixture =
                new Fixture(
                    enterpriseApplicationText);

            await fixture.Db.SaveChangesAsync();

            return fixture;
        }

        public async Task<ArtyRole> AddAssignedRoleAsync(
            string name,
            params string[] permissions)
        {
            var role =
                new ArtyRole
                {
                    Name =
                        name,
                    Scope =
                        "Organization"
                };

            var member =
                new User
                {
                    Id =
                        Guid.NewGuid().ToString(),
                    DisplayName =
                        name + " member"
                };

            Db.AddRange(
                role,
                member,
                new OrganizationMembership
                {
                    User =
                        member,
                    UserId =
                        member.Id,
                    Organization =
                        TargetOrganization,
                    OrganizationId =
                        TargetOrganization.Id,
                    Role =
                        role,
                    RoleId =
                        role.Id
                });

            foreach (var permission in permissions)
            {
                AddPermission(
                    role,
                    permission);
            }

            await Db.SaveChangesAsync();

            return role;
        }

        public void AddPermission(
            ArtyRole role,
            string key)
        {
            var permission =
                Db.Permissions.Local
                    .SingleOrDefault(
                        value =>
                            value.Name ==
                            key) ??
                new Permission
                {
                    Name =
                        key,
                    Module =
                        "test",
                    Description =
                        key
                };

            Db.RolePermissions.Add(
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

        public ValueTask DisposeAsync() =>
            Db.DisposeAsync();
    }
}
