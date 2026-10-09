namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveConnectedSurfaceContractTests
{
    [Fact]
    public void
        ConnectedEndpoint_IsRegisteredInsideGovernedExecutionGroup()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionEndpoints.cs");

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary();",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentExecutionObjectiveConnectedEndpoints.Map(",
            source,
            StringComparison.Ordinal);

        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveConnectedEndpoints.cs");

        Assert.Contains(
            "/nodes/{assessmentNodeId:guid}/objective/connected",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentObjective",
            endpoint,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ArtifactProjection_UsesCanonicalAssessmentRelationshipGraph()
    {
        var source =
            ReadArtifactProjectionService();

        Assert.Contains(
            "AssessmentArtifactRequirement",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentArtifactRequirementControlBinding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentObjectiveArtifactAssociation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "association.IsActive",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "association.ArtifactOwnerOrganizationId == organizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "requirement.ArtifactId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        DocumentationProjection_UsesCanonicalManagedDocumentsAndMappings()
    {
        var source =
            ReadConnectedService();

        Assert.Contains(
            "ManagedDocumentMapping",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ManagedDocument>()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "mapping.TargetType",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "mapping.TargetId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentNodeDocumentTargetType",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.Set<AssessmentObjectiveDocument",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.ObjectiveDocuments",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        FindingProjection_UsesCanonicalAssessmentFindingNodeRelationship()
    {
        var source =
            ReadConnectedService();

        Assert.Contains(
            "AssessmentFinding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "finding.AssessmentId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "finding.AssessmentFrameworkNodeId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!finding.IsArchived",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TaskProjection_UsesCanonicalWorkItemAssessmentNodeLinks()
    {
        var source =
            ReadConnectedService();

        Assert.Contains(
            "AssessmentWorkItemLink",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentWorkItem>()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkItemLinkTypes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentNode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!link.IsRevoked",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "item.AssessmentId ==",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ConnectedSections_ArePermissionGatedWithoutLeakingHiddenCounts()
    {
        var source =
            ReadConnectedService();

        Assert.Contains(
            "ArtyPermissions.Artifact.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Document.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "artifacts.Count",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "documentation.Count",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "findings.Count",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "tasks.Count",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ConnectedProjectionService_IsReadOnlyAndCreatesNoObjectiveLocalRecords()
    {
        var source =
            ReadConnectedService();

        Assert.DoesNotContain(
            "SaveChanges",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "SaveOperationalAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".Add(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.Set<AssessmentObjectiveArtifact",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.Set<AssessmentObjectiveFinding",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.Set<AssessmentObjectiveWorkItem",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.ObjectiveArtifacts",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.ObjectiveFindings",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.ObjectiveWorkItems",
            source,
            StringComparison.Ordinal);
    }

    private static string
        ReadConnectedService() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Execution",
            "AssessmentExecutionObjectiveConnectedTenantService.cs");

    private static string
        ReadArtifactProjectionService() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Execution",
            "AssessmentExecutionObjectiveArtifactProjectionTenantService.cs");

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

        throw new
            DirectoryNotFoundException(
                "Arty repository root could not be located.");
    }
}
