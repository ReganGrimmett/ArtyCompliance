namespace Arty.Api.Tests;

public sealed class
    ArtifactEvidenceRequestOrganizationProjectionContractTests
{
    [Fact]
    public void
        OrganizationSurface_UsesCanonicalEvidenceRequestService()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactEvidenceRequestEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/artifacts/evidence-requests",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "new ArtifactEvidenceRequestTenantService(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "service.GetForOrganizationAsync(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "OrganizationArtifactEvidenceRequest",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        OrganizationSurface_DeniesAssessmentAndExternalGrantScopeWidening()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactEvidenceRequestEndpoints.cs");

        Assert.Contains(
            "ResolveOrganizationReadContextAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.AssessmentId.HasValue ||",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Results.Forbid()",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(parts)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj"))
            )
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}