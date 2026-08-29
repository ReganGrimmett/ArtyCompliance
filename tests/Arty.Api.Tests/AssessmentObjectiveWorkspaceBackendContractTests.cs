using Arty.Api.Data.Tenant.Execution;
using Arty.Application.AssessmentExecution;
using Arty.Domain.Security;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveWorkspaceBackendContractTests
{
    [Fact]
    public void AssessmentMethods_NormalizeAndDeduplicate()
    {
        var success =
            AssessmentObjectiveWorkspaceRules
                .TryNormalizeAssessmentMethods(
                    new[]
                    {
                        " Interview ",
                        "interview",
                        "Examine",
                        "Test"
                    },
                    out var methods,
                    out var error);

        Assert.True(success);
        Assert.Null(error);

        Assert.Equal(
            new[]
            {
                "Interview",
                "Examine",
                "Test"
            },
            methods);
    }

    [Fact]
    public void AssessmentMethods_RejectExcessiveCount()
    {
        var methods =
            Enumerable
                .Range(
                    1,
                    AssessmentObjectiveWorkspaceRules
                        .MaximumAssessmentMethodCount +
                    1)
                .Select(
                    x => $"Method {x}")
                .ToArray();

        Assert.False(
            AssessmentObjectiveWorkspaceRules
                .TryNormalizeAssessmentMethods(
                    methods,
                    out var normalized,
                    out var error));

        Assert.Empty(normalized);
        Assert.NotNull(error);
    }

    [Fact]
    public void TrendingDetermination_NormalizesKnownValues()
    {
        Assert.Equal(
            AssessmentObjectiveTrendingDeterminations
                .TrendingMet,
            AssessmentObjectiveWorkspaceRules
                .NormalizeTrendingDetermination(
                    "trendingmet"));

        Assert.Equal(
            AssessmentObjectiveTrendingDeterminations
                .NeedsEvidence,
            AssessmentObjectiveWorkspaceRules
                .NormalizeTrendingDetermination(
                    "NEEDSEVIDENCE"));
    }

    [Fact]
    public void TrendingDetermination_RejectsUnknownValue()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () =>
                AssessmentObjectiveWorkspaceRules
                    .NormalizeTrendingDetermination(
                        "Unknown"));
    }

    [Fact]
    public void ProviderInternalNotes_RequireDelegatedProviderActor()
    {
        var target =
            Guid.NewGuid();

        var provider =
            Guid.NewGuid();

        Assert.True(
            AssessmentObjectiveWorkspaceRules
                .CanAccessProviderInternalNotes(
                    AccessPath.ProviderDelegated,
                    provider,
                    target));

        Assert.False(
            AssessmentObjectiveWorkspaceRules
                .CanAccessProviderInternalNotes(
                    AccessPath.DirectMember,
                    provider,
                    target));

        Assert.False(
            AssessmentObjectiveWorkspaceRules
                .CanAccessProviderInternalNotes(
                    AccessPath.ProviderDelegated,
                    null,
                    target));

        Assert.False(
            AssessmentObjectiveWorkspaceRules
                .CanAccessProviderInternalNotes(
                    AccessPath.ProviderDelegated,
                    target,
                    target));
    }

    [Fact]
    public void SharedObjectiveResult_ExcludesPrivateNotes()
    {
        var properties =
            typeof(
                AssessmentObjectiveWorkspaceResult)
                .GetProperties()
                .Select(
                    x => x.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "OrganizationFacingNotes",
            properties);

        Assert.DoesNotContain(
            "AssessorNotes",
            properties);

        Assert.DoesNotContain(
            "ProviderInternalNotes",
            properties);
    }

    [Fact]
    public void ExecutionNodeResult_ExposesOperationalMetadataOnly()
    {
        var properties =
            typeof(
                AssessmentExecutionNodeResult)
                .GetProperties()
                .Select(
                    x => x.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "AssessmentMethods",
            properties);

        Assert.Contains(
            "TrendingDetermination",
            properties);

        Assert.Contains(
            "AssignedAssessorUserId",
            properties);

        Assert.Contains(
            "DueDateUtc",
            properties);

        Assert.DoesNotContain(
            "AssessorNotes",
            properties);

        Assert.DoesNotContain(
            "ProviderInternalNotes",
            properties);
    }

    [Fact]
    public void ProviderInternalNote_PreservesTargetIdentity()
    {
        var properties =
            typeof(
                AssessmentExecutionProviderInternalNote)
                .GetProperties()
                .Select(
                    x => x.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "TargetOrganizationId",
            properties);

        Assert.Contains(
            "AssessmentId",
            properties);

        Assert.Contains(
            "AssessmentFrameworkNodeId",
            properties);

        Assert.Contains(
            "ProviderOrganizationId",
            properties);

        Assert.Contains(
            "ConcurrencyToken",
            properties);
    }

    [Fact]
    public void ObjectiveService_RequiresAssessmentScopeAndActiveAssessor()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectiveWorkspaceTenantService.cs");

        Assert.Contains(
            "current.AssessmentId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentAssessorAssignment",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "x.AssessorUserId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "x.IsActive",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireActiveAssessorAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ObjectiveEndpoints_PreserveTargetBoundaryAndProviderDatabaseRouting()
    {
        var executionSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionEndpoints.cs");

        var operationalSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        var connectedSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveConnectedEndpoints.cs");

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            executionSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveProviderActorAsync",
            executionSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "providerOrganizationId",
            executionSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "/nodes/{assessmentNodeId:guid}/objective/preparation-statuses",
            operationalSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "/nodes/{assessmentNodeId:guid}/objective/final-determination",
            operationalSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "resolver.CreateAsync(",
            operationalSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "/nodes/{assessmentNodeId:guid}/objective/connected",
            connectedSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "/nodes/{assessmentNodeId:guid}/objective/poam/plans",
            connectedSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "resolver.CreateAsync(",
            connectedSource,
            StringComparison.Ordinal);

        var canonicalObjectiveSources =
            string.Join(
                Environment.NewLine,
                operationalSource,
                connectedSource);

        Assert.DoesNotContain(
            "/nodes/{assessmentNodeId:guid}/workspace",
            canonicalObjectiveSources,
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
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        current.FullName,
                        "ArtyCompliance.sln")))
            {
                return current.FullName;
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "ArtyCompliance repository root could not be located.");
    }
}