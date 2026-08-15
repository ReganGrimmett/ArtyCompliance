using Arty.Application.Security;

namespace Arty.Api.Tests.Documents;

public sealed class ManagedDocumentRegistryEndpointContractTests
{
    [Fact]
    public void ManagedDocumentEndpoints_ExposeSeparatedSecurityBoundaries()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/document-registry",
            source);

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/documents",
            source);

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/framework-source/{sourceRole}",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.View",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.Upload",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.Review",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.Approve",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.Finalize",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.Export",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.ManageTemplates",
            source);

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Document.View));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Document.Finalize));
    }

    private static string ReadEndpointSource()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Endpoints",
                    "ManagedDocumentRegistryEndpoints.cs");

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "ManagedDocumentRegistryEndpoints.cs could not be located.");
    }
}