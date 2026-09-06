using System.IO;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactAssessmentUsageProjectionContractTests
{
    [Fact]
    public void
        AssessmentUseContract_ExposesDerivedOperationalMetadata()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantContracts.cs");

        Assert.Contains(
            "OrganizationArtifactAssessmentPrimaryResourceResult",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PrimaryResources",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SubmissionStatus",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "EvidenceRequestCount",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AssessmentUsageProjection_UsesCanonicalResourceAssignments()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.AssessmentUsage.cs");

        Assert.Contains(
            "AssessmentResourceAssignment",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResourceRoleDefinition",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assignment.IsActive",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assignment.IsPrimary",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!role.IsArchived",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AssessmentUsageProjection_DerivesSubmissionAndDueDateFromEvidenceRequests()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.AssessmentUsage.cs");

        Assert.Contains(
            "ArtifactEvidenceRequestAssociations",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactEvidenceRequests",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactOwnerOrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "TargetOrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ArtifactEvidenceRequestStatuses\s*\.\s*UpdateRequested",
            source);

        Assert.Matches(
            @"ArtifactEvidenceRequestStatuses\s*\.\s*EvidenceSubmitted",
            source);

        Assert.Contains(
            "ResolveAssessmentUsageDueAtUtc",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ArtifactDetail_IntegratesDerivedUsageAndCentralIdentityNames()
    {
        var tenantSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.cs");

        var endpointSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactLibraryEndpoints.cs");

        Assert.Contains(
            "LoadAssessmentUsageDerivedMetadataAsync",
            tenantSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "EvidenceRequestDueAtUtc",
            tenantSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Version Linked\"",
            tenantSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"Associated\"",
            tenantSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "EnrichAssessmentUsageDisplayNamesAsync",
            endpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "controlDb.Users",
            endpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "DisplayName",
            endpointSource,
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
                var path =
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine);

                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
