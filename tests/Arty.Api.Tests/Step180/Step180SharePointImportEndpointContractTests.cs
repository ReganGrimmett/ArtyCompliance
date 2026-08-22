using Arty.Api.Data.Tenant.Integrations.SharePoint;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Step180;

public sealed class
    Step180SharePointImportEndpointContractTests
{
    private const string Route =
        "/api/organizations/{organizationId:guid}/integrations/sharepoint/connections/{connectionId:guid}/versions/{connectionVersionId:guid}/items/{itemId}/import-document";

    [Fact]
    public void Import_requires_integration_and_document_upload()
    {
        using var factory =
            new WebApplicationFactory<Program>();

        _ =
            factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var endpoint =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Single(
                    candidate =>
                        string.Equals(
                            candidate.RoutePattern
                                .RawText,
                            Route,
                            StringComparison.Ordinal) &&
                        candidate.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                "POST",
                                StringComparer
                                    .OrdinalIgnoreCase) ==
                            true);

        var policies =
            endpoint.Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>()
                .Select(
                    metadata =>
                        metadata.Policy)
                .Where(
                    policy =>
                        !string.IsNullOrWhiteSpace(
                            policy))
                .ToArray();

        Assert.Contains(
            ArtyPermissions.Integration.Import,
            policies);

        Assert.Contains(
            ArtyPermissions.Document.Upload,
            policies);
    }

    [Fact]
    public void Governed_import_services_are_registered()
    {
        using var factory =
            new WebApplicationFactory<Program>();

        _ =
            factory.CreateClient();

        using var scope =
            factory.Services.CreateScope();

        Assert.NotNull(
            scope.ServiceProvider
                .GetService<
                    SharePointFileDownloadService>());

        Assert.NotNull(
            scope.ServiceProvider
                .GetService<
                    ArtifactObjectStorageTransferService>());

        Assert.NotNull(
            scope.ServiceProvider
                .GetService<
                    SharePointManagedDocumentImportTenantService>());
    }
}