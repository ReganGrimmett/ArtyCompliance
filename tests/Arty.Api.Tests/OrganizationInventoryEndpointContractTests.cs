using System.Net;
using Arty.Api.Endpoints;
using Arty.Api.Services.Administration;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Arty.Api.Tests;

public sealed class OrganizationInventoryEndpointContractTests
{
    public static TheoryData<string, string>
        InventoryEndpoints =>
        new()
        {
            {
                "/api/organizations/{organizationId:guid}/findings/inventory",
                ArtyPermissions.Finding.View
            },
            {
                "/api/organizations/{organizationId:guid}/evidence/inventory",
                ArtyPermissions.Artifact.View
            }
        };

    [Theory]
    [MemberData(
        nameof(InventoryEndpoints))]
    public void
        InventoryEndpoint_RequiresExpectedPermission(
            string route,
            string permission)
    {
        using var factory =
            CreateIsolatedFactory();

        _ =
            factory.CreateClient();

        var dataSource =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var endpoint =
            dataSource.Endpoints
                .OfType<RouteEndpoint>()
                .Single(
                    candidate =>
                        string.Equals(
                            candidate
                                .RoutePattern
                                .RawText,
                            route,
                            StringComparison.Ordinal) &&
                        candidate.Metadata
                            .GetMetadata<
                                HttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                HttpMethods.Get,
                                StringComparer
                                    .OrdinalIgnoreCase) ==
                        true);

        var authorization =
            endpoint.Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>();

        Assert.Contains(
            authorization,
            metadata =>
                string.Equals(
                    metadata.Policy,
                    permission,
                    StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(
        nameof(InventoryEndpoints))]
    public async Task
        InventoryEndpoint_UnauthenticatedRequest_IsRejected(
            string route,
            string permission)
    {
        _ = permission;

        using var factory =
            CreateIsolatedFactory();

        using var client =
            factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

        var requestPath =
            route.Replace(
                "{organizationId:guid}",
                Guid.NewGuid()
                    .ToString(),
                StringComparison.Ordinal);

        using var response =
            await client.GetAsync(
                requestPath);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public void
        InventoryEndpoints_ValidateTargetBeforeResolvingTenantDatabase()
    {
        var source =
            ReadInventoryEndpointSource();

        var findingStart =
            source.IndexOf(
                "GetFindingInventoryAsync(",
                StringComparison.Ordinal);

        var evidenceStart =
            source.IndexOf(
                "GetEvidenceInventoryAsync(",
                StringComparison.Ordinal);

        Assert.True(
            findingStart >= 0);

        Assert.True(
            evidenceStart >
            findingStart);

        var findingHandler =
            source[
                findingStart..
                evidenceStart];

        AssertTargetValidationPrecedesResolver(
            findingHandler,
            "finding inventory");

        var evidenceHandler =
            source[
                evidenceStart..];

        AssertTargetValidationPrecedesResolver(
            evidenceHandler,
            "evidence inventory");
    }

    [Fact]
    public void
        InventoryDtos_DoNotExposeProviderProprietaryConfiguration()
    {
        var prohibited =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase)
            {
                "ArtifactDefinition",
                "ArtifactDefinitionId",
                "ArtifactDefinitionVersion",
                "ArtifactDefinitionVersionId",
                "AssessmentStack",
                "AssessmentStackId",
                "ProviderStandard",
                "ProviderStandardId",
                "CollectionRecipe",
                "CollectionRecipeId",
                "AutomationRecipe",
                "AutomationRecipeId",
                "ProviderTemplate",
                "ProviderTemplateId",
                "Selector",
                "Selectors",
                "Query",
                "Queries",
                "WorkflowGraph",
                "Methodology"
            };

        var findingProperties =
            typeof(FindingInventoryItem)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToArray();

        var evidenceProperties =
            typeof(EvidenceInventoryItem)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToArray();

        Assert.DoesNotContain(
            findingProperties,
            property =>
                prohibited.Contains(
                    property));

        Assert.DoesNotContain(
            evidenceProperties,
            property =>
                prohibited.Contains(
                    property));
    }

    [Fact]
    public void
        InventoryContracts_ExposeRequiredTenantAndPagingMetadata()
    {
        var findingResponse =
            typeof(FindingInventoryResponse)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        var evidenceResponse =
            typeof(EvidenceInventoryResponse)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (
            var property in
            new[]
            {
                "OrganizationId",
                "Items",
                "TotalCount",
                "Page",
                "PageSize"
            })
        {
            Assert.Contains(
                property,
                findingResponse);

            Assert.Contains(
                property,
                evidenceResponse);
        }
    }

    // STEP240SC4BR2DDR1_ENDPOINT_HOST_ISOLATION
    //
    // These endpoint contracts verify authorization metadata and anonymous
    // rejection only. They must not start unrelated production background
    // synchronization workers that query the application database.
    private static WebApplicationFactory<Program>
        CreateIsolatedFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(
                builder =>
                {
                    builder.ConfigureTestServices(
                        services =>
                        {
                            var scheduledWorkers =
                                services
                                    .Where(
                                        descriptor =>
                                            descriptor.ServiceType ==
                                                typeof(IHostedService) &&
                                            descriptor.ImplementationType ==
                                                typeof(
                                                    ApplicationUserScheduledSynchronizationHostedService))
                                    .ToArray();

                            if (scheduledWorkers.Length != 1)
                            {
                                throw new InvalidOperationException(
                                    $"Expected exactly one Application User scheduled synchronization hosted-service registration; found {scheduledWorkers.Length}.");
                            }

                            services.Remove(
                                scheduledWorkers[0]);

                            /*
                             * STEP240SC4BR2DDR2_AUTHORIZATION_AUDIT_TEST_ISOLATION
                             *
                             * These endpoint contracts validate authorization
                             * metadata and anonymous rejection. Preserve the
                             * production denial-audit contract in its dedicated
                             * tests, but do not require a live control-plane
                             * database for this isolated HTTP contract host.
                             */
                            services.RemoveAll<
                                ISecurityAuditWriter>();

                            services.AddSingleton<
                                ISecurityAuditWriter,
                                EndpointContractAuditWriter>();
                        });
                });
    }
    private sealed class EndpointContractAuditWriter
        : ISecurityAuditWriter
    {
        public Task WriteAsync(
            SecurityAuditWriteRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(
                request);

            return Task.CompletedTask;
        }
    }
    private static void
        AssertTargetValidationPrecedesResolver(
            string handlerSource,
            string handlerName)
    {
        var validationIndex =
            handlerSource.IndexOf(
                "ValidateTargetContextAsync",
                StringComparison.Ordinal);

        var resolverIndex =
            handlerSource.IndexOf(
                "resolver.CreateAsync",
                StringComparison.Ordinal);

        Assert.True(
            validationIndex >= 0,
            $"{handlerName} is missing target-context validation.");

        Assert.True(
            resolverIndex >= 0,
            $"{handlerName} is missing tenant database resolution.");

        Assert.True(
            validationIndex <
            resolverIndex,
            $"{handlerName} must validate the active target organization before resolving its tenant database.");
    }

    private static string
        ReadInventoryEndpointSource()
    {
        var repositoryRoot =
            FindRepositoryRoot();

        var sourcePath =
            Path.Combine(
                repositoryRoot,
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationInventoryEndpoints.cs");

        Assert.True(
            File.Exists(
                sourcePath),
            $"Inventory endpoint source was not found at '{sourcePath}'.");

        return File.ReadAllText(
            sourcePath);
    }

    private static string
        FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located from the test runtime directory.");
    }
}
