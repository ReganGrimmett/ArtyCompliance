using Arty.Application.Security;

namespace Arty.Api.Tests.Documents;

public sealed class
    AssessmentDocumentWorkspaceEndpointContractTests
{
    [Fact]
    public void AssessmentDocuments_ExposeWorkspaceAndImmutableCaptureEndpoints()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}",
            source);

        Assert.Contains(
            "/documents",
            source);

        Assert.Contains(
            "/document-captures",
            source);

        Assert.Contains(
            "/document-captures/{captureId:guid}",
            source);

        Assert.Contains(
            "ArtyPermissions.Document.View",
            source);

        Assert.Contains(
            "ArtyPermissions.Assessment.Manage",
            source);

        Assert.DoesNotContain(
            "MapDelete",
            source);

        Assert.DoesNotContain(
            "MapPut",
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
                    "AssessmentDocumentWorkspaceEndpoints.cs");

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "AssessmentDocumentWorkspaceEndpoints.cs could not be located.");
    }
}