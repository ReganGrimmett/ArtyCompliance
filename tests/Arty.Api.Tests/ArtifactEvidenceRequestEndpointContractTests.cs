namespace Arty.Api.Tests;

public sealed class
    ArtifactEvidenceRequestEndpointContractTests
{
    [Fact]
    public void
        Endpoints_UseCanonicalAssessmentScopedBoundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactEvidenceRequestEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/evidence-requests",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        AssertRoutePermission(
            source,
            "group.MapGet(\n                \"\",",
            "ArtyPermissions.Artifact.View");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}\"",
            "ArtyPermissions.Artifact.View");
    }

    [Fact]
    public void
        Mutations_UseTransitionSpecificPermissions()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactEvidenceRequestEndpoints.cs");

        AssertRoutePermission(
            source,
            "group.MapPost(\n                \"\",",
            "ArtyPermissions.Artifact.Review");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/assignment\"",
            "ArtyPermissions.Work.Assign");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/start\"",
            "ArtyPermissions.Artifact.Upload");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/submit\"",
            "ArtyPermissions.Artifact.Upload");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/review\"",
            "ArtyPermissions.Artifact.Review");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/request-update\"",
            "ArtyPermissions.Artifact.Review");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/accept\"",
            "ArtyPermissions.Artifact.Approve");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/cancel\"",
            "ArtyPermissions.Artifact.Review");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/not-applicable\"",
            "ArtyPermissions.Artifact.Approve");

        AssertRoutePermission(
            source,
            "\"/{evidenceRequestId:guid}/artifacts/{artifactId:guid}/link\"",
            "ArtyPermissions.Artifact.Upload");
    }

    [Fact]
    public void
        Api_DoesNotExposeArbitraryClientControlledStatusTransition()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactEvidenceRequestEndpoints.cs");

        Assert.DoesNotContain(
            "string ToStatus",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "request.ToStatus",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactEvidenceRequestStatuses.InProgress",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactEvidenceRequestStatuses.EvidenceSubmitted",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactEvidenceRequestStatuses.UnderReview",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactEvidenceRequestStatuses.Accepted",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ExternalGrant_ReadsRequireExactAssessmentAndMutationsFailClosed()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactEvidenceRequestEndpoints.cs");

        Assert.Contains(
            "!current.AssessmentId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!current.AccessGrantId.HasValue",
            source,
            StringComparison.Ordinal);

        var mutationResolver =
            source.IndexOf(
                "ResolveMutationContextAsync(",
                StringComparison.Ordinal);

        Assert.True(
            mutationResolver >= 0);

        var externalGuard =
            source.IndexOf(
                "AccessPath.ExternalGrant",
                mutationResolver,
                StringComparison.Ordinal);

        var forbid =
            source.IndexOf(
                "Results.Forbid()",
                externalGuard,
                StringComparison.Ordinal);

        Assert.True(
            externalGuard >
                mutationResolver);

        Assert.True(
            forbid >
                externalGuard);
    }

    [Fact]
    public void
        Assignment_UsesCanonicalParticipantDirectoryAndConditionalAssignPermission()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtifactEvidenceRequestEndpoints.cs");

        Assert.Contains(
            "AssessmentParticipantDirectoryService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsResourceCandidateAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Assign",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "request.AssignedToUserId.HasValue",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Program_MapsEvidenceRequestEndpointsExactlyOnce()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Equal(
            1,
            CountOccurrences(
                source,
                "app.MapArtifactEvidenceRequestEndpoints();"));
    }

    private static void AssertRoutePermission(
        string source,
        string routeMarker,
        string permission)
    {
        var routeIndex =
            source.IndexOf(
                routeMarker,
                StringComparison.Ordinal);

        Assert.True(
            routeIndex >= 0,
            $"Route marker not found: {routeMarker}");

        var length =
            Math.Min(
                700,
                source.Length -
                    routeIndex);

        var region =
            source.Substring(
                routeIndex,
                length);

        Assert.Contains(
            permission,
            region,
            StringComparison.Ordinal);
    }

    private static int CountOccurrences(
        string source,
        string marker)
    {
        var count = 0;
        var index = 0;

        while (
            (
                index =
                    source.IndexOf(
                        marker,
                        index,
                        StringComparison.Ordinal)
            ) >= 0
        )
        {
            count++;
            index += marker.Length;
        }

        return count;
    }

    private static string ReadRepositoryFile(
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
                .Concat(parts)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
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