namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveConnectedExpansionContractTests
{
    [Fact]
    public void
        Discussion_UsesAuthoritativeEmptyStateInsteadOfInventedContent()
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
            "No Further Discussion is provided for this Objective.",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "SourceAvailable: false",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "Discussion: null",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "FurtherDiscussion: null",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "context.Node.AssessmentProcedureGuidance",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Discussion: context.",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "FurtherDiscussion: context.",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        FindingCreation_DelegatesToCanonicalFindingServiceAndPinsObjective()
    {
        var service =
            ReadService();

        Assert.Contains(
            "findingService.CreateAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "new CreateAssessmentFindingRequest(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessmentNodeId,",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.Create",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new AssessmentFinding",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PoamCreation_DelegatesToCanonicalServiceAndPinsObjectiveAndRequirement()
    {
        var service =
            ReadService();

        Assert.Contains(
            "poamService.CreateItemAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "new CreatePoamItemRequest(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentFrameworkNode",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ParentAssessmentNodeId",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "parent.NodeKey",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "The selected Finding is not linked to this Objective.",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.Manage",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new AssessmentPoamItem",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        TaskCreation_UsesCanonicalWorkItemAndAssessmentNodeLinkAtomically()
    {
        var service =
            ReadService();

        Assert.Contains(
            "CreateWorkItemAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddLinkAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkItemLinkTypes",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AssessmentNode",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "BeginTransactionAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "CommitAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "RollbackAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Create",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new AssessmentObjectiveTask",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PoamProjection_IsDerivedFromCanonicalNodeOrObjectiveFindingRelationships()
    {
        var service =
            ReadService();

        Assert.Contains(
            "AssessmentPoamItem",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentPoamPlan",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "item.AssessmentFrameworkNodeId ==",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "findingIds.Contains(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "!item.IsArchived",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "!plan.IsArchived",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AggregateHistory_ProjectsCanonicalDomainAuditStreams()
    {
        var service =
            ReadService();

        foreach (
            var required in new[]
            {
                "AssessmentObjectiveOperationalRevision",
                "AssessmentFindingHistory",
                "AssessmentPoamHistory",
                "AssessmentWorkItemHistory",
                "ManagedDocumentRegistryAuditEvent",
                "ArtifactLifecycleEvent",
                "ArtifactEvidenceGovernanceAuditEvent"
            })
        {
            Assert.Contains(
                required,
                service,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            ".AssessmentObjective",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ViewHistory",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireObjectivePermission(",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AggregateHistory_DoesNotLeakCanonicalDomainsWithoutViewPermissions()
    {
        var service =
            ReadService();

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.View",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Document.View",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact.View",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ConnectedCapabilities_ExposeCanonicalViewAndCreateAuthority()
    {
        var service =
            ReadService();

        Assert.Contains(
            "GetObjectiveConnectedCapabilitiesAsync(",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.Create",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.Manage",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Create",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ExpandedRoutes_RemainInsideExistingObjectiveExecutionSurface()
    {
        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveConnectedEndpoints.cs");

        foreach (
            var route in new[]
            {
                "/objective/connected",
                "/objective/capabilities",
                "/objective/discussion",
                "/objective/poam",
                "/objective/history/aggregate",
                "/objective/findings",
                "/objective/poam/{planId:guid}/items",
                "/objective/tasks"
            })
        {
            Assert.Contains(
                route,
                endpoint,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "ArtyPermissions.Finding.Create",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.Manage",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Create",
            endpoint,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ExpansionCreatesNoObjectiveLocalCanonicalCopies()
    {
        var service =
            ReadService();

        Assert.DoesNotContain(
            "class AssessmentObjectiveFinding",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "class AssessmentObjectivePoam",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "class AssessmentObjectiveTask",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.Set<AssessmentObjectiveFinding",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.Set<AssessmentObjectivePoam",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "db.Set<AssessmentObjectiveTask",
            service,
            StringComparison.Ordinal);
    }

    private static string
        ReadService() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Execution",
            "AssessmentExecutionObjectiveConnectedExpansionTenantService.cs");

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