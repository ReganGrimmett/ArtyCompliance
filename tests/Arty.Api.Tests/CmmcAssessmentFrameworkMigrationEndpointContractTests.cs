namespace Arty.Api.Tests.Frameworks;

public sealed class
    CmmcAssessmentFrameworkMigrationEndpointContractTests
{
    [Fact]
    public void
        Migration_route_is_explicit_target_bounded_and_requires_assessment_manage()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentFrameworkEndpoints.cs");

        Assert.Contains(
            "STEP238GE_TARGET_ORGANIZATION_BOUNDARY",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        var routeIndex =
            source.IndexOf(
                "\"/migrate-cmmc-version\"",
                StringComparison.Ordinal);

        Assert.True(
            routeIndex >= 0);

        var permissionIndex =
            source.IndexOf(
                "ArtyPermissions.Assessment.Manage",
                routeIndex,
                StringComparison.Ordinal);

        Assert.True(
            permissionIndex >
                routeIndex);
    }

    [Fact]
    public void
        Migration_handler_preserves_actor_target_and_assessment_scope()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentFrameworkEndpoints.cs");

        foreach (var required in new[]
        {
            "STEP238GE_MIGRATION_HANDLER_SECURITY_CONTEXT",
            "current.TargetOrganizationId",
            "current.AssessmentId.HasValue",
            "current.UserId",
            "current.ActorOrganizationId",
            "current.AccessPath.ToString()",
            "current.Designation?.ToString()",
            "current.AccessGrantId",
            "request.ExpectedConcurrencyToken",
            "request.Reason"
        })
        {
            Assert.Contains(
                required,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Generic_framework_publication_does_not_migrate_assessments()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FrameworksEndpoints.cs");

        Assert.DoesNotContain(
            "CmmcAssessmentFrameworkMigrationService",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "/migrate-cmmc-version",
            source,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var solution =
                Path.Combine(
                    directory.FullName,
                    "ArtyCompliance.sln");

            if (File.Exists(solution))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(
                            segments)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located from the test output directory.");
    }
}