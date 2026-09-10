namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveRichTextEditLeaseContractTests
{
    [Fact]
    public void
        NarrativeRequestsPreserveExistingConstructorsAndExposeLeaseCredentials()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveOperationalContracts.cs");

        foreach (
            var recordName
            in new[]
            {
                "UpdateAssessmentObjectiveImplementationStatementRequest",
                "UpdateAssessmentObjectiveSummaryNotesRequest",
                "UpdateAssessmentObjectiveC3PaoAssessmentNotesRequest"
            })
        {
            var start =
                source.IndexOf(
                    recordName,
                    StringComparison.Ordinal);

            Assert.InRange(
                start,
                0,
                source.Length - 1);

            var next =
                source.IndexOf(
                    "public sealed record",
                    start + recordName.Length,
                    StringComparison.Ordinal);

            var region =
                next > start
                    ? source.Substring(
                        start,
                        next - start)
                    : source.Substring(
                        start);

            Assert.Contains(
                "Guid? ExpectedOperationalConcurrencyToken",
                region,
                StringComparison.Ordinal);

            Assert.Contains(
                "EditLeaseToken",
                region,
                StringComparison.Ordinal);

            Assert.Contains(
                "EditLeaseClientInstanceId",
                region,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        AllThreeNarrativeRoutesRequireOwnedActiveObjectiveLease()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        Assert.Equal(
            3,
            Count(
                source,
                "RequireOwnedActiveAsync("));

        Assert.Equal(
            3,
            Count(
                source,
                ".AssessmentObjectiveNarrative"));

        Assert.Equal(
            3,
            Count(
                source,
                "request.EditLeaseToken"));

        Assert.Equal(
            3,
            Count(
                source,
                "request.EditLeaseClientInstanceId"));
    }

    [Fact]
    public void
        LeaseValidationRunsBeforeReferenceValidation()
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
                "/nodes/{assessmentNodeId:guid}/objective/implementation-statement",
                "/nodes/{assessmentNodeId:guid}/objective/summary-notes",
                "/nodes/{assessmentNodeId:guid}/objective/c3pao-assessment-notes"
            })
        {
            var routeIndex =
                source.IndexOf(
                    route,
                    StringComparison.Ordinal);

            Assert.InRange(
                routeIndex,
                0,
                source.Length - 1);

            var next =
                source.IndexOf(
                    "group.Map",
                    routeIndex + route.Length,
                    StringComparison.Ordinal);

            var region =
                next > routeIndex
                    ? source.Substring(
                        routeIndex,
                        next - routeIndex)
                    : source.Substring(
                        routeIndex);

            var leaseIndex =
                region.IndexOf(
                    "RequireOwnedActiveAsync(",
                    StringComparison.Ordinal);

            var referenceIndex =
                region.IndexOf(
                    "referenceValidator",
                    StringComparison.Ordinal);

            Assert.True(
                leaseIndex >= 0);

            Assert.True(
                referenceIndex >= 0);

            Assert.True(
                leaseIndex >
                referenceIndex);

            var validationCallIndex =
                region.IndexOf(
                    ".ValidateAsync(",
                    StringComparison.Ordinal);

            Assert.True(
                validationCallIndex >
                leaseIndex);
        }
    }

    [Fact]
    public void
        LeaseFailuresUseCanonicalErrorProjection()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveOperationalEndpoints.cs");

        Assert.Contains(
            "GovernedRichTextEditLeaseTenantException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.Code",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.Lease",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "exception.StatusCode",
            source,
            StringComparison.Ordinal);
    }

    private static int Count(
        string source,
        string value)
    {
        var count =
            0;

        var index =
            0;

        while (
            (
                index =
                    source.IndexOf(
                        value,
                        index,
                        StringComparison.Ordinal)
            ) >= 0
        )
        {
            count++;

            index +=
                value.Length;
        }

        return count;
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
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
                        "tests"))
            )
            {
                var path =
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine);

                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
