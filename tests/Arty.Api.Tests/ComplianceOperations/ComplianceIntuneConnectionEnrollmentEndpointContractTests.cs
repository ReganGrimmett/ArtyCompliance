using System.Text.RegularExpressions;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceIntuneConnectionEnrollmentEndpointContractTests
{
    [Fact]
    public void
        Authenticated_routes_are_target_bound_and_require_source_configuration()
    {
        var source =
            EndpointSource();

        Assert.Contains(
            "EnforceTargetOrganizationBoundary",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/compliance-operations/connections/intune/enrollments",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*Configure",
            source);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.AssessmentId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.TargetOrganizationId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Package_download_returns_zip_with_governed_integrity_headers()
    {
        var source =
            EndpointSource();

        foreach (
            var marker in
                new[]
                {
                    "\"/package\"",
                    "ComplianceIntuneOnboardingPackageService",
                    "\"application/zip\"",
                    "X-Arty-Enrollment-Id",
                    "X-Arty-Enrollment-Expires-At",
                    "X-Arty-Package-Sha256",
                    "\"no-store\""
                })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Anonymous_completion_authenticates_package_before_tenant_resolution()
    {
        var source =
            EndpointSource();

        Assert.Contains(
            ".AllowAnonymous()",
            source,
            StringComparison.Ordinal);

        var signature =
            source.IndexOf(
                "ValidatePackageSignatureAsync",
                StringComparison.Ordinal);

        var resolver =
            source.IndexOf(
                "CreateForTrustedMaintenanceAsync",
                StringComparison.Ordinal);

        var completion =
            source.IndexOf(
                "service.CompleteAsync",
                StringComparison.Ordinal);

        Assert.True(
            signature >= 0);

        Assert.True(
            resolver > signature);

        Assert.True(
            completion > resolver);
    }

    [Fact]
    public void
        Activation_is_authenticated_target_bound_and_configure_authorized()
    {
        var source =
            EndpointSource();

        Assert.Contains(
            "\"/{enrollmentId:guid}/activate\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ActivateAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceIntuneConnectionActivationTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ActivateComplianceIntuneConnectionEnrollmentRequest",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.AssessmentId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*Configure",
            source);
    }

    private static string
        EndpointSource() =>
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceIntuneConnectionEnrollmentEndpoints.cs");

    private static string
        ReadRepositoryFile(
            params string[] segments)
    {
        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    FindRepositoryRoot()
                }
                .Concat(
                    segments)
                .ToArray()));
    }

    private static string
        FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "ArtyCompliance.sln")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "ArtyCompliance repository root was not found.");
    }
}