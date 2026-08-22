using Arty.Application.Security;

namespace Arty.Api.Tests.Documents;

public sealed class
    ManagedDocumentEditingEndpointContractTests
{
    [Fact]
    public void EditingEndpoints_SeparateViewFromMutationPermissions()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/documents/{documentId:guid}/editing",
            source);

        Assert.Contains(
            "/lease",
            source);

        Assert.Contains(
            "/heartbeat",
            source);

        Assert.Contains(
            "/autosave",
            source);

        Assert.Contains(
            "/release",
            source);

        Assert.Contains(
            "/revisions",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.View",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.Manage",
            source);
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
                    "ManagedDocumentEditingEndpoints.cs");

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "ManagedDocumentEditingEndpoints.cs could not be located.");
    }
}