using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Headers;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentWorkspaceIsolationTests
{
    [Fact]
    public async Task WorkspaceEndpoint_OtherOrganization_FailsClosed()
    {
        await using var factory =
            new ArtyApiFactory();

        Guid allowedOrganizationId;
        Guid otherOrganizationId;
        string token;

        using var scope =
            factory.Services.CreateScope();

        var db =
            scope.ServiceProvider
                .GetRequiredService<
                    Arty.Api.Data.ArtyDbContext>();

        var user =
            new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Workspace Isolation User",
                IsActive = true
            };

        var allowed =
            new Organization
            {
                Name = "Workspace Allowed",
                Slug = $"allowed-{Guid.NewGuid():N}",
                IsActive = true
            };

        var other =
            new Organization
            {
                Name = "Workspace Other",
                Slug = $"other-{Guid.NewGuid():N}",
                IsActive = true
            };

        db.AddRange(
            user,
            allowed,
            other);

        await db.SaveChangesAsync();

        allowedOrganizationId =
            allowed.Id;

        otherOrganizationId =
            other.Id;

        var tokenService =
            scope.ServiceProvider
                .GetRequiredService<IJwtTokenService>();

        token =
            tokenService.GenerateToken(
                user,
                allowedOrganizationId);

        var client =
            factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        var response =
            await client.GetAsync(
                $"/api/organizations/{otherOrganizationId}/assessments/{Guid.NewGuid()}/workspace");

        Assert.True(
            response.StatusCode == HttpStatusCode.NotFound ||
            response.StatusCode == HttpStatusCode.Forbidden);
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


