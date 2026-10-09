namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveCanonicalConnectedProjectionContractTests
{
    [Fact]
    public void ArtifactProjection_UsesCanonicalLifecycleAndVersionMetadata()
    {
        var contracts =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveConnectedContracts.cs");

        foreach (
            var token in new[]
            {
                "VersionNumber",
                "Status",
                "Source",
                "CreatedBy",
                "CollectionDateUtc",
                "UpdatedAtUtc"
            })
        {
            Assert.Contains(
                token,
                contracts,
                StringComparison.Ordinal);
        }

        var service =
            ArtifactProjectionService();

        Assert.Contains(
            "db.Artifacts",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "db.ArtifactVersions",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "CurrentFinalizedVersionId",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void DocumentProjection_UsesCanonicalDefinitionAndVersionMetadata()
    {
        var service =
            ConnectedService();

        Assert.Contains(
            "ManagedDocumentDefinitionVersion",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ManagedDocumentDefinition",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ManagedDocumentVersion",
            service,
            StringComparison.Ordinal);

        var contracts =
            ConnectedContracts();

        foreach (
            var token in new[]
            {
                "DocumentType",
                "OwnerOrganizationId",
                "VersionNumber",
                "PageEnd",
                "SectionAnchor",
                "BindingMode",
                "UpdatedAtUtc"
            })
        {
            Assert.Contains(
                token,
                contracts,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void FindingProjection_RemainsCanonicalAndExposesLifecycleDates()
    {
        var service =
            ConnectedService();

        Assert.Contains(
            "db.Set<",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentFinding>()",
            service,
            StringComparison.Ordinal);

        var contracts =
            ConnectedContracts();

        foreach (
            var token in new[]
            {
                "Statement",
                "CreatedAtUtc",
                "UpdatedAtUtc",
                "ResolvedAtUtc",
                "ClosedAtUtc"
            })
        {
            Assert.Contains(
                token,
                contracts,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TaskProjection_RemainsCanonicalWorkManagement()
    {
        var service =
            ConnectedService();

        Assert.Contains(
            "AssessmentWorkItemLink",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentWorkItem>()",
            service,
            StringComparison.Ordinal);

        var contracts =
            ConnectedContracts();

        foreach (
            var token in new[]
            {
                "Description",
                "OwnerResourceRoleDefinitionId",
                "StartAtUtc",
                "CompletedAtUtc",
                "UpdatedAtUtc"
            })
        {
            Assert.Contains(
                token,
                contracts,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Discussion_DoesNotInventFrameworkContent()
    {
        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

        Assert.Contains(
            "No Discussion is provided for this Objective.",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "No Further Discussion is provided for this Objective.",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "SourceAvailable: false",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".Guidance",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PoamProjection_UsesCanonicalCompletionAndUpdateState()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

        Assert.Contains(
            "item.ActualCompletionDateUtc",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "item.UpdatedAtUtc",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ConnectedWorkspace_RemainsPermissionScoped()
    {
        var service =
            ConnectedService();

        foreach (
            var permission in new[]
            {
                "ArtyPermissions.Artifact.View",
                "ArtyPermissions.Document.View",
                "ArtyPermissions.Finding.View",
                "ArtyPermissions.Work.View"
            })
        {
            Assert.Contains(
                permission,
                service,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "RequireObjectiveContextAsync",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireOperationalObjectiveNode",
            service,
            StringComparison.Ordinal);
    }

    private static string
        ConnectedService() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Execution",
            "AssessmentExecutionObjectiveConnectedTenantService.cs");

    private static string
        ArtifactProjectionService() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Execution",
            "AssessmentExecutionObjectiveArtifactProjectionTenantService.cs");

    private static string
        ConnectedContracts() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Execution",
            "AssessmentObjectiveConnectedContracts.cs");

    private static string
        ReadRepositoryFile(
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
                .Concat(
                    parts)
                .ToArray()));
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
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj")))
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
