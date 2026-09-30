using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceDefenderConnectionEnrollmentGuiSeamTests
{
    private static string RepositoryRoot()
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        for (
            var depth = 0;
            current is not null &&
                depth < 12;
            depth++,
            current = current.Parent)
        {
            if (
                File.Exists(
                    Path.Combine(
                        current.FullName,
                        "ArtyCompliance.sln")))
            {
                return current.FullName;
            }
        }

        throw new InvalidOperationException(
            "ArtyCompliance repository root could not be resolved.");
    }

    private static string Source(
        params string[] path) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    RepositoryRoot()
                }
                .Concat(
                    path)
                .ToArray()));

    [Fact]
    public void
        Endpoint_exposes_resumable_current_and_source_catalog_under_sources_configure()
    {
        var source =
            Source(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceDefenderConnectionEnrollmentEndpoints.cs");

        Assert.Contains(
            "\"/current\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"/microsoft-sources\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Sources",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Configure",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Tenant_service_reuses_the_canonical_Microsoft_source_eligibility_authority()
    {
        var source =
            Source(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceDefenderConnectionEnrollmentTenantService.cs");

        Assert.Contains(
            "GetCurrentAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.IsCurrent",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ListMicrosoftSourcesAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveMicrosoftIdentityAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ApplicationUserSyncSourceVersion",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Gui_support_seams_do_not_add_Microsoft_secret_material()
    {
        var contracts =
            Source(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceDefenderConnectionEnrollmentContracts.cs");

        var service =
            Source(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceDefenderConnectionEnrollmentTenantService.cs");

        Assert.DoesNotContain(
            "ClientSecret",
            contracts,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "ClientSecret",
            service,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "ComplianceDefenderMicrosoftSourceOption",
            contracts,
            StringComparison.Ordinal);
    }
}