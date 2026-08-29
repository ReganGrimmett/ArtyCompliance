namespace Arty.Api.Tests;

public sealed class AssessmentExecutionEndpointContractTests
{
    [Fact]
    public void ExecutionEndpoints_UseDedicatedPermissions()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionEndpoints.cs");

        Assert.Contains(
            "AssessmentExecution.View",
            source);

        Assert.Contains(
            "AssessmentExecution.Edit",
            source);

        /*
         * Final Objective determination is no longer available
         * through the generic Assessment Execution endpoint.
         */
        Assert.DoesNotContain(
            "\"/nodes/{assessmentNodeId:guid}/determination\"",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "\"/nodes/{assessmentNodeId:guid}/narrative\"",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "\"/nodes/{assessmentNodeId:guid}/workspace\"",
            source,
            StringComparison.Ordinal);

        /*
         * Provider Internal Notes remain a distinct
         * Provider-delegated private capability.
         */
        Assert.Contains(
            "\"/nodes/{assessmentNodeId:guid}/provider-internal-notes\"",
            source,
            StringComparison.Ordinal);

        var objectiveSource =
            ReadSource(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        Assert.Contains(
            "/objective/final-determination",
            objectiveSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".SetFinalDetermination",
            objectiveSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void LegacyFrameworkDeterminationRoute_IsRetired()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentFrameworkEndpoints.cs");

        Assert.Contains(
            "RetiredLegacyDetermination",
            source);

        Assert.Contains(
            "StatusCodes.Status410Gone",
            source);

        Assert.Contains(
            "AssessmentExecution",
            source);

        Assert.DoesNotContain(
            "\"/nodes/{assessmentNodeId:guid}\"," +
            Environment.NewLine +
            "                UpdateDeterminationAsync)",
            source);
    }

    [Fact]
    public void ExecutionService_FailsClosedOnTargetAndFinalizedAssessment()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionTenantService.cs");

        Assert.Contains(
            "current.TargetOrganizationId !=",
            source);

        Assert.Contains(
            "assessment.IsFinalized",
            source);

        Assert.Contains(
            "Reopen it before changing execution state",
            source);

        Assert.Contains(
            "BuiltInCmmcFrameworkCatalog.PolicyProfile",
            source);

        Assert.Contains(
            "NormalizeRolledUpDetermination",
            source);

        Assert.Contains(
            "FrameworkNodeTypes.Requirement",
            source);
    }

    [Fact]
    public void ExecutionHistory_CapturesAuthorizationContext()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionTenantService.cs");

        Assert.Contains(
            "ActorOrganizationId",
            source);

        Assert.Contains(
            "TargetOrganizationId",
            source);

        Assert.Contains(
            "AccessPath",
            source);

        Assert.Contains(
            "Designation",
            source);

        Assert.Contains(
            "AccessGrantId",
            source);
    }

    [Fact]
    public void ExecutionMutation_InvalidatesOperationalReadiness()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionTenantService.cs");

        Assert.Contains(
            "Step 172 is the authoritative operational",
            source);

        Assert.Matches(
            @"assessment\.ReadinessPercent\s*=\s*null;",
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