using Xunit;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveHistoryPresentationContractTests
{
    [Fact]
    public void
        AggregateHistoryContract_ExposesHumanReadableIdentityProjection()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveConnectedExpansionContracts.cs");

        foreach (
            var expected in new[]
            {
                "ActorDisplayName",
                "ActorOrganizationName",
                "TargetOrganizationName"
            })
        {
            Assert.Contains(
                expected,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        AggregateHistoryEndpoint_EnrichesAuthorizedHistoryFromCanonicalControlPlane()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveConnectedEndpoints.cs");

        foreach (
            var expected in new[]
            {
                "ArtyDbContext controlDb",
                "AssessmentParticipantDirectoryService",
                "ResolveUsersAsync",
                "ResolveOrganizationNamesAsync",
                "ActorDisplayName =",
                "ActorOrganizationName =",
                "TargetOrganizationName ="
            })
        {
            Assert.Contains(
                expected,
                source,
                StringComparison.Ordinal);
        }

        var tenantQueryIndex =
            source.IndexOf(
                "GetObjectiveAggregateHistoryAsync",
                StringComparison.Ordinal);

        var directoryIndex =
            source.IndexOf(
                "AssessmentParticipantDirectoryService",
                tenantQueryIndex,
                StringComparison.Ordinal);

        Assert.True(
            tenantQueryIndex >= 0);

        Assert.True(
            directoryIndex >
            tenantQueryIndex);
    }

    [Fact]
    public void
        ParticipantDirectory_BatchesCanonicalOrganizationNameResolution()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "Assessments",
                "AssessmentParticipantDirectoryService.cs");

        foreach (
            var expected in new[]
            {
                "ResolveOrganizationNamesAsync",
                "_controlDb",
                ".Organizations",
                "ToDictionaryAsync"
            })
        {
            Assert.Contains(
                expected,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        AggregateHistoryContract_RetainsRawForensicProvenance()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveConnectedExpansionContracts.cs");

        foreach (
            var expected in new[]
            {
                "ActorUserId",
                "ActorOrganizationId",
                "TargetOrganizationId",
                "AccessPath",
                "Designation",
                "AccessGrantId",
                "BeforeJson",
                "AfterJson",
                "DetailJson"
            })
        {
            Assert.Contains(
                expected,
                source,
                StringComparison.Ordinal);
        }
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

        while (
            directory is not null
        )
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