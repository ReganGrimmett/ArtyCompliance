namespace Arty.Api.Tests.Applicability;

public sealed class ArtifactApplicabilityEndpointContractTests
{
    [Fact]
    public void EndpointSurface_UsesGranularPermissions()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactApplicabilityEndpoints.cs");

        Assert.Contains(
            "ArtyPermissions.Applicability.View",
            source);

        Assert.Contains(
            "ArtyPermissions.Applicability.ManageCatalog",
            source);

        Assert.Contains(
            "ArtyPermissions.Applicability.ManageScope",
            source);

        Assert.Contains(
            "ArtyPermissions.Applicability.ManageSettings",
            source);
    }

    [Fact]
    public void EndpointSurface_IsTargetOrganizationScoped()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactApplicabilityEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/artifact-applicability",
            source);

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/applicability",
            source);

        Assert.Contains(
            "DefinitionSchemaActorContextFactory",
            source);

        Assert.Contains(
            "resolver.CreateAsync(",
            source);
    }

    [Fact]
    public void Program_MapsApplicabilityEndpoints()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "app.MapArtifactApplicabilityEndpoints();",
            source);
    }

    private static string ReadSource(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(segments)
                    .ToArray());

            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "Repository source file was not found.");
    }
}