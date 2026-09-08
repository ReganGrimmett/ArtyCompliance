namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextEditLeaseContractTests
{
    [Fact]
    public void
        LeasePersistence_UsesOneCanonicalRowPerResource()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextEditingModelConfiguration.cs");

        Assert.Contains(
            "TargetOrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResourceType",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResourceId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".IsUnique()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".IsConcurrencyToken()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        GenericEndpoint_DoesNotPretendOnePermissionCoversEveryResource()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "GovernedRichTextEditLeaseEndpoints.cs");

        Assert.Contains(
            ".RequireAuthorization()",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".RequirePermission(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        HeartbeatSteadyState_DoesNotAuditButExpirationDoes()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextEditLeaseTenantService.cs");

        var heartbeatStart =
            source.IndexOf(
                "HeartbeatAsync(",
                StringComparison.Ordinal);

        Assert.InRange(
            heartbeatStart,
            0,
            source.Length - 1);

        var releaseStart =
            source.IndexOf(
                "ReleaseAsync(",
                heartbeatStart,
                StringComparison.Ordinal);

        Assert.InRange(
            releaseStart,
            heartbeatStart + 1,
            source.Length - 1);

        var heartbeatRegion =
            source.Substring(
                heartbeatStart,
                releaseStart -
                    heartbeatStart);

        /*
         * Expiration is a meaningful lease lifecycle transition
         * and therefore must remain auditable.
         */
        Assert.Contains(
            "EditLeaseExpired",
            heartbeatRegion,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddAudit(",
            heartbeatRegion,
            StringComparison.Ordinal);

        /*
         * Successful heartbeat renewal is operational traffic.
         * Everything after the explicit steady-state marker must
         * update persistence without producing an audit event.
         */
        const string steadyStateMarker =
            "Intentionally no audit event for heartbeat.";

        var steadyStateStart =
            heartbeatRegion.IndexOf(
                steadyStateMarker,
                StringComparison.Ordinal);

        Assert.InRange(
            steadyStateStart,
            0,
            heartbeatRegion.Length - 1);

        var steadyStateRegion =
            heartbeatRegion.Substring(
                steadyStateStart);

        Assert.Contains(
            "LastHeartbeatAtUtc",
            heartbeatRegion,
            StringComparison.Ordinal);

        Assert.Contains(
            "LeaseExpiresAtUtc",
            heartbeatRegion,
            StringComparison.Ordinal);

        Assert.Contains(
            "SaveLeaseMutationAsync(",
            steadyStateRegion,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "AddAudit(",
            steadyStateRegion,
            StringComparison.Ordinal);

        Assert.Contains(
            "RecommendedHeartbeatInterval",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        ResourceAuthorization_IsExplicitlyFailClosed()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "RichText",
                "GovernedRichTextEditLeaseTenantService.cs");

        Assert.Contains(
            "ArtyPermissions.Artifact.Upload",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "EditImplementationStatement",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "EditSummaryNotes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "EditC3PaoAssessmentNotes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assessment_scope_mismatch",
            source,
            StringComparison.Ordinal);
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
