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

namespace Arty.Api.Tests.Definitions;

internal sealed class DefinitionSchemaApiFactory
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

                services.AddDbContext<ArtyDbContext>(
                    options =>
                        options.UseInMemoryDatabase(
                            _databaseName));
            });
    }

    public async Task<DefinitionSchemaTokenScenario>
        CreateDirectMemberTokenAsync(
            params string[] permissions)
    {
        using var scope =
            Services.CreateScope();

        var db =
            scope.ServiceProvider
                .GetRequiredService<
                    ArtyDbContext>();

        var user =
            new User
            {
                Id =
                    Guid.NewGuid().ToString(),

                Email =
                    $"{Guid.NewGuid():N}@example.test",

                DisplayName =
                    "Definition Schema API User",

                IsActive =
                    true
            };

        var organization =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Definition Schema Organization",

                Slug =
                    $"definition-schema-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        var otherOrganization =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Other Definition Organization",

                Slug =
                    $"definition-other-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        var role =
            new ArtyRole
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    $"Definition Schema Role {Guid.NewGuid():N}",

                Scope =
                    "Organization"
            };

        foreach (
            var permissionName
            in permissions.Distinct(
                StringComparer.Ordinal))
        {
            var permission =
                await db.Permissions
                    .SingleOrDefaultAsync(
                        x =>
                            x.Name ==
                                permissionName);

            if (permission is null)
            {
                permission =
                    new Permission
                    {
                        Id =
                            Guid.NewGuid(),

                        Name =
                            permissionName,

                        Module =
                            "framework"
                    };

                db.Permissions.Add(
                    permission);
            }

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
            otherOrganization,
            role,
            membership);

        await db.SaveChangesAsync();

        var tokenService =
            scope.ServiceProvider
                .GetRequiredService<
                    IJwtTokenService>();

        var token =
            tokenService.GenerateToken(
                user,
                organization.Id);

        return
            new DefinitionSchemaTokenScenario(
                token,
                organization.Id,
                otherOrganization.Id);
    }
}

internal sealed record
    DefinitionSchemaTokenScenario(
        string Token,
        Guid OrganizationId,
        Guid OtherOrganizationId);