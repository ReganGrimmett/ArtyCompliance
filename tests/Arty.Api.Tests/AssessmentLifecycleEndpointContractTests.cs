using System.Net;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentLifecycleEndpointContractTests
{
    [Fact]
    public async Task LifecycleEndpoint_UnknownAssessment_ReturnsNotFoundOrFailure()
    {
        await using var factory =
            new ArtyApiFactory();

        var client =
            factory.CreateClient();

        var response =
            await client.PostAsync(
                $"/api/organizations/{Guid.NewGuid()}/assessments/{Guid.NewGuid()}/lifecycle/QaSubmitted",
                null);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }


    private sealed class ArtyApiFactory :
        WebApplicationFactory<Program>
    {
        private readonly string _databaseName =
            Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(
            IWebHostBuilder builder)
        {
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




