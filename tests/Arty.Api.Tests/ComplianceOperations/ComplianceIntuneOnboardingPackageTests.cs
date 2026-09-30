using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Services.ComplianceOperations.Microsoft;

using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceIntuneOnboardingPackageTests
{
    [Fact]
    public void
        Package_contains_exact_expected_files()
    {
        var package =
            Service().Build(
                Issue(
                    "Commercial"));

        using var archive =
            Archive(
                package);

        Assert.Equal(
            new[]
            {
                "Connect-ArtyIntune.ps1",
                "README.txt",
                "arty-intune-enrollment.json"
            },
            archive.Entries
                .Select(
                    value =>
                        value.FullName)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray());
    }

    [Fact]
    public void
        Manifest_is_bound_to_existing_organization_identity_without_credentials()
    {
        var issue =
            Issue(
                "Commercial");

        var package =
            Service().Build(
                issue);

        using var archive =
            Archive(
                package);

        var manifest =
            Text(
                archive,
                "arty-intune-enrollment.json");

        using var json =
            JsonDocument.Parse(
                manifest);

        var root =
            json.RootElement;

        Assert.Equal(
            issue.Enrollment.TargetOrganizationId,
            root.GetProperty(
                    "targetOrganizationId")
                .GetGuid());

        Assert.Equal(
            issue.Enrollment.DirectoryTenantId,
            root.GetProperty(
                    "directoryTenantId")
                .GetGuid());

        Assert.Equal(
            issue.Enrollment.ClientId,
            root.GetProperty(
                    "clientId")
                .GetGuid());

        Assert.Equal(
            issue.Enrollment.ServicePrincipalId,
            root.GetProperty(
                    "servicePrincipalId")
                .GetGuid());

        Assert.Equal(
            "DeviceManagementManagedDevices.Read.All",
            Assert.Single(
                root.GetProperty(
                        "requiredPermissions")
                    .EnumerateArray())
                .GetString());

        Assert.Equal(
            ComplianceIntuneOnboardingPackageService
                .GraphResourceApplicationId,
            root.GetProperty(
                    "graphResourceApplicationId")
                .GetString());

        Assert.DoesNotContain(
            "CredentialReference",
            manifest,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "ClientSecret",
            manifest,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "secretref:",
            manifest,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void
        Package_contains_only_short_lived_arty_capability_as_sensitive_material()
    {
        var issue =
            Issue(
                "Commercial");

        var package =
            Service().Build(
                issue);

        using var archive =
            Archive(
                package);

        var manifest =
            Text(
                archive,
                "arty-intune-enrollment.json");

        Assert.Contains(
            issue.EnrollmentToken,
            manifest,
            StringComparison.Ordinal);

        Assert.Contains(
            issue.PackageSignature,
            manifest,
            StringComparison.Ordinal);

        Assert.Contains(
            issue.Enrollment.PackageFingerprint,
            manifest,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ARTY_STEP240P_TEST_SECRET",
            manifest,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "password",
            manifest,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(
        "Commercial",
        "Global",
        "https://graph.microsoft.com")]
    [InlineData(
        "GCC",
        "Global",
        "https://graph.microsoft.com")]
    [InlineData(
        "GCCHigh",
        "USGov",
        "https://graph.microsoft.us")]
    public void
        Package_uses_cloud_specific_graph_authority(
            string cloud,
            string expectedEnvironment,
            string expectedGraphBase)
    {
        var package =
            Service().Build(
                Issue(
                    cloud));

        using var archive =
            Archive(
                package);

        using var json =
            JsonDocument.Parse(
                Text(
                    archive,
                    "arty-intune-enrollment.json"));

        Assert.Equal(
            expectedEnvironment,
            json.RootElement
                .GetProperty(
                    "graphEnvironment")
                .GetString());

        Assert.Equal(
            expectedGraphBase,
            json.RootElement
                .GetProperty(
                    "graphBaseUri")
                .GetString());
    }

    [Fact]
    public void
        Script_verifies_tenant_existing_service_principal_and_dynamic_intune_role()
    {
        var package =
            Service().Build(
                Issue(
                    "Commercial"));

        using var archive =
            Archive(
                package);

        var script =
            Text(
                archive,
                "Connect-ArtyIntune.ps1");

        foreach (
            var marker in
                new[]
                {
                    "Connect-MgGraph",
                    "Application.Read.All",
                    "AppRoleAssignment.ReadWrite.All",
                    "Get-MgContext",
                    "authenticatedTenantId",
                    "servicePrincipalId",
                    "graphResourceApplicationId",
                    "DeviceManagementManagedDevices.Read.All",
                    "allowedMemberTypes",
                    "appRoleAssignments",
                    "Invoke-MgGraphRequest",
                    "Invoke-RestMethod",
                    "packageSignature",
                    "packageFingerprint",
                    "Disconnect-MgGraph"
                })
        {
            Assert.Contains(
                marker,
                script,
                StringComparison.Ordinal);
        }

        Assert.DoesNotContain(
            "clientSecret",
            script,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "New-MgApplication",
            script,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "New-MgServicePrincipal",
            script,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void
        Script_is_idempotent_for_existing_machine_read_assignment()
    {
        var package =
            Service().Build(
                Issue(
                    "Commercial"));

        using var archive =
            Archive(
                package);

        var script =
            Text(
                archive,
                "Connect-ArtyIntune.ps1");

        Assert.Contains(
            "$existingAssignments.Count -eq",
            script,
            StringComparison.Ordinal);

        Assert.Contains(
            "$verifiedAssignments.Count -ne",
            script,
            StringComparison.Ordinal);

        Assert.Contains(
            "Multiple identical Intune DeviceManagementManagedDevices.Read.All",
            script,
            StringComparison.Ordinal);
    }

        [Fact]
    public void
        Readme_explains_application_oauth_principal_and_temporary_capability()
    {
        var package =
            Service().Build(
                Issue(
                    "Commercial"));

        using var archive =
            Archive(
                package);

        var readme =
            Text(
                archive,
                "README.txt");

        Assert.Contains(
            "does NOT create another App Registration",
            readme,
            StringComparison.Ordinal);

        Assert.Contains(
            "credential-bearing service principal",
            readme,
            StringComparison.Ordinal);

        Assert.Contains(
            "short-lived one-time Arty",
            readme,
            StringComparison.Ordinal);

        Assert.Contains(
            "delete the package",
            readme,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Download_endpoint_requires_configure_authority_and_returns_zip()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceIntuneConnectionEnrollmentEndpoints.cs");

        Assert.Contains(
            "\"/package\"",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*Configure",
            source);

        Assert.Contains(
            "ComplianceIntuneOnboardingPackageService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"application/zip\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "X-Arty-Enrollment-Id",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "X-Arty-Enrollment-Expires-At",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "X-Arty-Package-Sha256",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ValidatePackageSignatureAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AllowAnonymous()",
            source,
            StringComparison.Ordinal);

        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "MapComplianceIntuneConnectionEnrollmentEndpoints(app)",
            program,
            StringComparison.Ordinal);
    }
    private static
        ComplianceIntuneOnboardingPackageService
        Service() =>
            new();

    private static
        ComplianceIntuneConnectionEnrollmentIssue
        Issue(
            string cloud)
    {
        var now =
            DateTime.UtcNow;

        var target =
            Guid.NewGuid();

        var enrollmentId =
            Guid.NewGuid();

        var state =
            new
                ComplianceIntuneConnectionEnrollmentState(
                    EnrollmentId:
                        enrollmentId,

                    TargetOrganizationId:
                        target,

                    ArtyInstanceId:
                        Guid.NewGuid(),

                    ConnectorType:
                        ComplianceIntuneConnectionEnrollmentRules
                            .ConnectorType,

                    Status:
                        "Pending",

                    IsCurrent:
                        true,

                    IdentityProviderId:
                        Guid.NewGuid(),

                    EnterpriseApplicationId:
                        Guid.NewGuid(),

                    DirectoryTenantId:
                        Guid.NewGuid(),

                    ClientId:
                        Guid.NewGuid(),

                    ServicePrincipalId:
                        Guid.NewGuid(),

                    SourceConnectionId:
                        Guid.NewGuid(),

                    SourceConnectionVersionId:
                        Guid.NewGuid(),

                    CloudEnvironment:
                        cloud,

                    RequiredPermissions:
                        new[]
                        {
                            "DeviceManagementManagedDevices.Read.All"
                        },

                    PackageFingerprint:
                        new string(
                            'a',
                            64),

                    IssuedAtUtc:
                        now,

                    ExpiresAtUtc:
                        now.AddMinutes(
                            20),

                    SubmittedAtUtc:
                        null,

                    ConsumedAtUtc:
                        null,

                    RevokedAtUtc:
                        null,

                    FailedCompletionAttempts:
                        0,

                    IntuneConnectionId:
                        null,

                    IntuneConnectionVersionId:
                        null,

                    ConcurrencyToken:
                        Guid.NewGuid());

        return new(
            state,
            "temporary-one-time-enrollment-token",
            new string(
                'b',
                64),
            $"https://arty.example.test/api/organizations/{target:D}/compliance-operations/connections/intune/enrollments/{enrollmentId:D}/complete");
    }

    private static ZipArchive Archive(
        ComplianceIntuneOnboardingPackage
            package)
    {
        return new ZipArchive(
            new MemoryStream(
                package.Content),
            ZipArchiveMode.Read,
            leaveOpen:
                false);
    }

    private static string Text(
        ZipArchive archive,
        string name)
    {
        var entry =
            archive.GetEntry(
                name);

        Assert.NotNull(
            entry);

        using var reader =
            new StreamReader(
                entry!.Open());

        return reader.ReadToEnd();
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    ".git")))
        {
            directory =
                directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException(
                "Repository root could not be located.");
        }

        var path =
            segments.Aggregate(
                directory.FullName,
                Path.Combine);

        return File.ReadAllText(
            path);
    }
}