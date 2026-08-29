namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveLegacyRetirementContractTests
{
    [Fact]
    public void
        LegacyObjectiveRoutes_AreNotPubliclyMapped()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionEndpoints.cs");

        foreach (
            var route in new[]
            {
                "/nodes/{assessmentNodeId:guid}/workspace",
                "/nodes/{assessmentNodeId:guid}/narrative",
                "/nodes/{assessmentNodeId:guid}/determination",
                "/nodes/{assessmentNodeId:guid}/assessor-notes",
                "/nodes/{assessmentNodeId:guid}/assessor-notes/history",
                "/nodes/{assessmentNodeId:guid}/history"
            })
        {
            Assert.DoesNotContain(
                "\"" + route + "\"",
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        CanonicalObjectiveMutationRoutes_AreRegistered()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        foreach (
            var route in new[]
            {
                "/objective/preparation-statuses",
                "/objective/trending",
                "/objective/implementation-statement",
                "/objective/summary-notes",
                "/objective/c3pao-evidence-statuses",
                "/objective/final-determination",
                "/objective/c3pao-assessment-notes",
                "/objective/history"
            })
        {
            Assert.Contains(
                route,
                source,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            ".SetFinalDetermination",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EditC3PaoEvidenceStatus",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EditC3PaoAssessmentNotes",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        CanonicalObjectivePublicContracts_DoNotExposeRetiredExecutionFields()
    {
        var operationalContracts =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveOperationalContracts.cs");

        foreach (
            var retired in new[]
            {
                "WorkflowStatus",
                "EvaluationState",
                "AssessmentMethods",
                "AssignedAssessorUserId",
                "DueDateUtc",
                "OrganizationFacingNotes",
                "AssessorNotes",
                "TrendingMet",
                "TrendingNotMet"
            })
        {
            Assert.DoesNotContain(
                retired,
                operationalContracts,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "PreparationStatuses",
            operationalContracts,
            StringComparison.Ordinal);

        Assert.Contains(
            "TrendingDetermination",
            operationalContracts,
            StringComparison.Ordinal);

        Assert.Contains(
            "C3PaoEvidenceStatuses",
            operationalContracts,
            StringComparison.Ordinal);

        Assert.Contains(
            "FinalDetermination",
            operationalContracts,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ProviderInternalNotes_RemainPrivateAndDelegated()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionEndpoints.cs");

        Assert.Contains(
            "\"/nodes/{assessmentNodeId:guid}/provider-internal-notes\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"/nodes/{assessmentNodeId:guid}/provider-internal-notes/history\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveProviderActorAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanAccessProviderInternalNotes(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Provider Internal Notes require the active Provider-delegated Assessment context.",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LegacyPersistence_RemainsAvailableForHistoricalCompatibility()
    {
        var model =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionModels.cs");

        Assert.Contains(
            "AssessmentExecutionNodeState",
            model,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentMethodsJson",
            model,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssignedAssessorUserId",
            model,
            StringComparison.Ordinal);

        Assert.Contains(
            "DueDateUtc",
            model,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessorNotes",
            model,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Retirement_DoesNotDeleteAssessmentOrFrameworkWorkflowInfrastructure()
    {
        var assessment =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "Assessment.cs");

        var framework =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "Frameworks",
                "FrameworkRules.cs");

        Assert.Contains(
            "WorkflowState",
            assessment,
            StringComparison.Ordinal);

        Assert.Contains(
            "FrameworkWorkflowStates",
            framework,
            StringComparison.Ordinal);

        Assert.Contains(
            "NeedsEvidence",
            framework,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ExecutionEndpointStillRegistersCanonicalObjectiveEndpointGroups()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionEndpoints.cs");

        Assert.Contains(
            "AssessmentExecutionObjectiveOperationalEndpoints.Map(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentExecutionObjectiveConnectedEndpoints.Map(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary();",
            source,
            StringComparison.Ordinal);
    }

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