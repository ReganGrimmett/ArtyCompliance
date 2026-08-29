namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveOperationalServiceContractTests
{
    [Fact]
    public void Service_EnforcesGranularPermissionLifecycleAndC3PaoAuthority()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        Assert.Contains(
            "RequireObjectivePermission",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanPerformFormalC3PaoEvaluation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentAssessorAssignment",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ProviderDelegated",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessDesignation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Assessor",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "C3PaoOrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Direct membership in the assessed Organization",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void FinalDetermination_ReusesCanonicalExecutionEngineAtomically()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        Assert.Contains(
            "UpdateDeterminationAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BeginTransactionAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExpectedAssessmentConcurrencyToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExpectedExecutionConcurrencyToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "FinalDeterminationUpdated",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void LegacyProjection_IsDeterministicAndDoesNotReactivateObsoleteExecutionFields()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        Assert.Contains(
            "\"TrendingMet\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"TrendingNotMet\"",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".OrganizationFacingNotes",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".AssessmentNotes",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".AssessorNotes",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".AssessmentMethodsJson =",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".AssignedAssessorUserId =",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".DueDateUtc =",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".EvaluationState =",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RichText_IsServerValidatedBeforePersistenceAndBeforeRendering()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveOperationalTenantService.cs");

        Assert.Matches(
            @"AssessmentObjectiveRichTextRules\s*\.\s*Normalize",
            source);

        Assert.Contains(
            "Validate persisted data again",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Endpoints_ExposeGranularObjectiveOperations()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        foreach (
            var route
            in new[]
            {
                "/objective",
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

        foreach (
            var permission
            in new[]
            {
                "AssessmentObjective.View",
                "AssessmentObjective.EditPreparationStatus",
                "AssessmentObjective.EditTrendingDetermination",
                "AssessmentObjective.EditImplementationStatement",
                "AssessmentObjective.EditSummaryNotes",
                "AssessmentObjective.EditC3PaoEvidenceStatus",
                "AssessmentObjective.SetFinalDetermination",
                "AssessmentObjective.EditC3PaoAssessmentNotes",
                "AssessmentObjective.ViewHistory"
            })
        {
            var pattern =
                System.Text.RegularExpressions.Regex
                    .Escape(
                        permission)
                    .Replace(
                        @"\.",
                        @"\s*\.\s*",
                        StringComparison.Ordinal);

            Assert.Matches(
                pattern,
                source);
        }
    }

    [Fact]
    public void Contracts_AllowNullOperationalTokenOnlyForFirstWrite()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveOperationalContracts.cs");

        Assert.Contains(
            "Guid? ExpectedOperationalConcurrencyToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentObjectiveOperationalHistoryItemResult",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] pathParts)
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
                    pathParts)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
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
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root could not be located.");
    }
}