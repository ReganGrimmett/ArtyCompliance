namespace Arty.Api.Tests;

public sealed class
    AssessmentRevisionAppendOnlyTrackingContractTests
{
    [Fact]
    public void
        ExistingAssessmentEndpoints_AddRevisionsThroughDbSet()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentsEndpoints.cs");

        var update =
            Slice(
                source,
                "UpdateAssessmentAsync(",
                "FinalizeAssessmentAsync(");

        var finalize =
            Slice(
                source,
                "FinalizeAssessmentAsync(",
                "ReopenAssessmentAsync(");

        var reopenStart =
            source.IndexOf(
                "ReopenAssessmentAsync(",
                StringComparison.Ordinal);

        Assert.True(
            reopenStart >= 0);

        var reopenTail =
            source[
                reopenStart..];

        AssertRevisionUsesDbSet(
            update);

        AssertRevisionUsesDbSet(
            finalize);

        Assert.Contains(
            "tenantDb.AssessmentRevisions.Add(",
            reopenTail,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AssessmentConfiguration_AddsRevisionThroughDbSet()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentConfigurationTenantService.cs");

        var advanceStart =
            source.IndexOf(
                "private static void AdvanceAssessment(",
                StringComparison.Ordinal);

        Assert.True(
            advanceStart >= 0);

        var advanceSource =
            source[
                advanceStart..];

        Assert.Contains(
            "TenantDbContext db",
            advanceSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "db.AssessmentRevisions.Add(",
            advanceSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "assessment.Revisions.Add(",
            advanceSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        AssessmentRevision_RemainsAppendOnlyAuditRecord()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "AssessmentRevision.cs");

        Assert.Contains(
            "Guid.NewGuid()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "public Guid Id",
            source,
            StringComparison.Ordinal);
    }

    private static void
        AssertRevisionUsesDbSet(
            string source)
    {
        Assert.Contains(
            "tenantDb.AssessmentRevisions.Add(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "assessment.Revisions.Add(",
            source,
            StringComparison.Ordinal);
    }

    private static string
        Slice(
            string source,
            string startMarker,
            string endMarker)
    {
        var start =
            source.IndexOf(
                startMarker,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        var end =
            source.IndexOf(
                endMarker,
                start + startMarker.Length,
                StringComparison.Ordinal);

        Assert.True(
            end > start);

        return source.Substring(
            start,
            end - start);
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

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}