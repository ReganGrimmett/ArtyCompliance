using Xunit;


namespace Arty.Api.Tests;


public sealed class ArtifactTypeEndpointContractTests
{
    [Fact]
    public void
        Routes_AreTargetScopedAndPermissionProtected()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactTypeEndpoints.cs");


        Assert.Contains(
            "/api/organizations/{organizationId:guid}/artifacts/settings/types",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "ArtyPermissions.Artifact.View",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "GovernanceManage",
            source,
            StringComparison.Ordinal);
    }


    [Fact]
    public void
        Mutations_UseCanonicalActorAndTenantResolution()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactTypeEndpoints.cs");


        Assert.Contains(
            "DefinitionSchemaActorContextFactory.TryCreate",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "ICurrentSecurityContext",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "TenantDbContextResolver",
            source,
            StringComparison.Ordinal);
    }


    [Fact]
    public void
        Api_ExposesLifecycleWithoutPhysicalDelete()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactTypeEndpoints.cs");


        Assert.Contains(
            "/{artifactTypeDefinitionId:guid}/active",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "SetArtifactTypeActiveCommand",
            source,
            StringComparison.Ordinal);


        Assert.DoesNotContain(
            "MapDelete(",
            source,
            StringComparison.Ordinal);
    }


    [Fact]
    public void
        Program_MapsArtifactTypeEndpoints()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Program.cs");


        Assert.Contains(
            "app.MapArtifactTypeEndpoints();",
            source,
            StringComparison.Ordinal);
    }


    [Fact]
    public void
        Api_MapsConcurrencyAndProviderOwnershipFailures()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactTypeEndpoints.cs");


        Assert.Contains(
            "ArtifactTypeConcurrencyException",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "artifact_type.concurrency",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "artifact_type.provider_context_required",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "artifact_type.provider_owner_mismatch",
            source,
            StringComparison.Ordinal);


        Assert.Contains(
            "StatusCodes.Status403Forbidden",
            source,
            StringComparison.Ordinal);
    }


    private static string Read(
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


        while(directory is not null)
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
