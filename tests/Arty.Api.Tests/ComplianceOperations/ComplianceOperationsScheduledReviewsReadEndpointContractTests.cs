namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsScheduledReviewsReadEndpointContractTests
{
    [Fact]
    public void Target_aware_list_and_detail_routes_are_mapped()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsScheduledReviewEndpoints.cs");

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/scheduled-reviews\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/scheduled-reviews/{scheduledReviewId:guid}",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ListScheduledReviewsReadAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetScheduledReviewReadAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Read_handlers_are_non_cacheable_and_expose_governed_filters()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsScheduledReviewEndpoints.cs");

        Assert.Contains(
            "assignedToMeOnly",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "overdueOnly",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "scopeKeys",
            source,
            StringComparison.Ordinal);

        Assert.True(
            Count(
                source,
                "\"no-store\"") >=
            2);
    }

    [Fact]
    public void Read_api_authorizes_before_tenant_resolution_and_preserves_snapshot_model()
    {
        var api =
            Read(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsReviewsReadApiService.cs");

        var method =
            api.IndexOf(
                "ListScheduledReviewsAsync(",
                StringComparison.Ordinal);

        var require =
            api.IndexOf(
                "_access.RequireAsync",
                method,
                StringComparison.Ordinal);

        var create =
            api.IndexOf(
                "_resolver.CreateAsync",
                method,
                StringComparison.Ordinal);

        Assert.True(
            method >= 0);

        Assert.True(
            require > method);

        Assert.True(
            create > require);

        var readService =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsReviewsReadService.cs");

        Assert.Contains(
            "value.SnapshotJson",
            readService,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.SnapshotFingerprint",
            readService,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ResolveSnapshotsAsync",
            readService,
            StringComparison.Ordinal);
    }

    private static int Count(
        string source,
        string value)
    {
        var count =
            0;

        var start =
            0;

        while (
            (
                start =
                    source.IndexOf(
                        value,
                        start,
                        StringComparison.Ordinal)
            ) >=
            0)
        {
            count++;
            start +=
                value.Length;
        }

        return count;
    }

    private static string Read(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        segments)
                    .ToArray());

            if (File.Exists(path))
            {
                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "Repository file could not be located.");
    }
}