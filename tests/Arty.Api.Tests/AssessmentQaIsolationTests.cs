using System.Net;
using System.Net.Http.Headers;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentQaIsolationTests
{
    [Fact]
    public async Task QaEndpoint_OtherOrganization_FailsClosed()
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
                .GetRequiredService<ArtyDbContext>();

        var user =
            new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "QA Isolation User",
                IsActive = true
            };

        var allowed =
            new Organization
            {
                Name = "QA Allowed",
                Slug = $"qa-allowed-{Guid.NewGuid():N}",
                IsActive = true
            };

        var other =
            new Organization
            {
                Name = "QA Other",
                Slug = $"qa-other-{Guid.NewGuid():N}",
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

        token =
            scope.ServiceProvider
                .GetRequiredService<IJwtTokenService>()
                .GenerateToken(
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
                $"/api/organizations/{otherOrganizationId}/assessments/{Guid.NewGuid()}/qa");

        Assert.True(
            response.StatusCode == HttpStatusCode.NotFound ||
            response.StatusCode == HttpStatusCode.Forbidden);
    }


    private sealed class ArtyApiFactory :
        WebApplicationFactory<Program>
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
                        new Dictionary<string,string?>
                        {
                            ["Jwt:Key"] =
                                "ARTY_TEST_ONLY_KEY_0123456789_ABCDEFGHIJKLMNOPQRSTUVWXYZ",

                            ["Jwt:Issuer"] =
                                "ArtyCompliance",

                            ["Jwt:Audience"] =
                                "ArtyUsers"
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

