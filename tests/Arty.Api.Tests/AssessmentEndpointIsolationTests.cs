using System.Net;
using System.Net.Http.Headers;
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

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentEndpointIsolationTests
{
    [Theory]
    [InlineData(
        "assessment.create",
        "/api/organizations/{0}/assessments")]
    [InlineData(
        "assessment.manage",
        "/api/organizations/{0}/assessments/00000000-0000-0000-0000-000000000001/finalize")]
    public async Task MutationEndpoints_OtherOrganization_FailClosed(
        string permissionName,
        string routeTemplate)
    {
        await using var factory =
            new ArtyApiFactory();

        Guid allowedOrganizationId;
        Guid otherOrganizationId;
        string token;

        using (
            var scope =
                factory.Services.CreateScope())
        {
            var db =
                scope.ServiceProvider
                    .GetRequiredService<
                        ArtyDbContext>();

            var user =
                new User
                {
                    Id =
                        Guid.NewGuid()
                            .ToString(),

                    DisplayName =
                        "Assessment Isolation User",

                    IsActive =
                        true
                };

            var allowed =
                new Organization
                {
                    Name =
                        "Assessment Allowed",

                    Slug =
                        $"assessment-allowed-{Guid.NewGuid():N}",

                    IsActive =
                        true
                };

            var other =
                new Organization
                {
                    Name =
                        "Assessment Other",

                    Slug =
                        $"assessment-other-{Guid.NewGuid():N}",

                    IsActive =
                        true
                };

            var permission =
                new Permission
                {
                    Name =
                        permissionName,

                    Module =
                        "assessment"
                };

            var role =
                new ArtyRole
                {
                    Name =
                        "Assessment Mutation Role",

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

            var membership =
                new OrganizationMembership
                {
                    UserId =
                        user.Id,

                    User =
                        user,

                    OrganizationId =
                        allowed.Id,

                    Organization =
                        allowed,

                    RoleId =
                        role.Id,

                    Role =
                        role
                };

            db.AddRange(
                user,
                allowed,
                other,
                permission,
                role,
                membership);

            await db.SaveChangesAsync();

            allowedOrganizationId =
                allowed.Id;

            otherOrganizationId =
                other.Id;

            var tokenService =
                scope.ServiceProvider
                    .GetRequiredService<
                        IJwtTokenService>();

            token =
                tokenService.GenerateToken(
                    user,
                    allowedOrganizationId);
        }

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var route =
            string.Format(
                routeTemplate,
                otherOrganizationId);

        HttpResponseMessage response;

        if (permissionName ==
            "assessment.create")
        {
            response =
                await client.PostAsync(
                    route,
                    new StringContent(
                        "{}",
                        System.Text.Encoding.UTF8,
                        "application/json"));
        }
        else
        {
            response =
                await client.PostAsync(
                    route,
                    new StringContent(
                        "{}",
                        System.Text.Encoding.UTF8,
                        "application/json"));
        }

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private sealed class ArtyApiFactory
        : WebApplicationFactory<Program>
    {
        private readonly string _databaseName =
            Guid.NewGuid()
                .ToString();

        protected override void ConfigureWebHost(
            IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(
                (_, configuration) =>
                {
                    configuration
                        .AddInMemoryCollection(
                            new Dictionary<
                                string,
                                string?>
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
                        DbContextOptions<
                            ArtyDbContext>>();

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