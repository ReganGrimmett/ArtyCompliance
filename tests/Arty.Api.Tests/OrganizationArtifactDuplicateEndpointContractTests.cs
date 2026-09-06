namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactDuplicateEndpointContractTests
{
    [Fact]
    public void
        DuplicateEndpoint_IsTargetScopedAndArtifactUploadProtected()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "\"/{artifactId:guid}/duplicate\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "DuplicateAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact.Upload",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        DuplicateService_DoesNotCopyEvidenceOrAssessmentRelationships()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.Duplicate.cs");

        Assert.Contains(
            "CurrentVersionId =\n                    null",
            Normalize(source),
            StringComparison.Ordinal);

        Assert.Contains(
            "CurrentFinalizedVersionId =\n                    null",
            Normalize(source),
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentId =\n                    null",
            Normalize(source),
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new ArtifactVersion",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new AssessmentArtifactAssociation",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new AssessmentObjectiveArtifactAssociation",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        DuplicateService_ReusesGovernedMappingApplicabilityAndCreationConfiguration()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.Duplicate.cs");

        Assert.Contains(
            "LoadArtifactApplicabilityAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ValidateApplicabilitySelectionsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "LoadObjectiveMappingsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveObjectiveMappingsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddApplicabilitySelectionRows",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddObjectiveMappingRows",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddCreationConfigurationRow",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CopiedAutomationBindings =\n                    false",
            Normalize(source),
            StringComparison.Ordinal);
    }

    private static string Normalize(
        string value)
    {
        return value.Replace(
            "\r\n",
            "\n",
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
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
                        "tests"))
            )
            {
                return File.ReadAllText(
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
