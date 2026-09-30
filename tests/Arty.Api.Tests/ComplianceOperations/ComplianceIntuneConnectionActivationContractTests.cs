using System.Text.RegularExpressions;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceIntuneConnectionActivationContractTests
{
    [Fact]
    public void
        Activation_independently_proves_Intune_access_through_Microsoft_Graph()
    {
        var source =
            ActivationSource();

        foreach (
            var marker in
                new[]
                {
                    "ComplianceMicrosoftGraphClient",
                    "ComplianceMicrosoftResolvedConnection",
                    "RequiredManagedDevicesPermission",
                    "/v1.0/deviceManagement/managedDevices?$top=1&$select=id",
                    "GetPageAsync",
                    "artimation.connection.enrollment.validated"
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
        Activation_publishes_versioned_graph_connection_and_binds_Intune_source()
    {
        var source =
            ActivationSource();

        foreach (
            var marker in
                new[]
                {
                    "ArtimationConnectionTenantService",
                    "CreateArtimationConnectionCommand",
                    "PublishArtimationConnectionVersionCommand",
                    "MicrosoftGraphServiceType",
                    "ComplianceMicrosoftConnectionMetadata",
                    "ComplianceOperationsSourceKeys",
                    ".Intune",
                    "SaveSectionAsync",
                    "IntuneConnectionId",
                    "IntuneConnectionVersionId",
                    "artimation.connection.enrollment.activated",
                    "IntuneConnectionKey"
                })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }

        Assert.DoesNotMatch(
            new Regex(
                @"existingIntuneConnection.*?value\.ServiceType\s*==\s*ComplianceMicrosoftRuntimeRules\s*\.\s*MicrosoftGraphServiceType",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void
        Activation_reuses_opaque_credential_authority_without_secret_material()
    {
        var source =
            ActivationSource();

        Assert.Contains(
            "sourceConnection.CredentialReference",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "secretref:",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "ClientSecret",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "CredentialValue",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "SecretValue",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void
        Runtime_service_principal_may_differ_from_source_principal()
    {
        var source =
            ActivationSource();

        Assert.Matches(
            new Regex(
                @"ObservedServicePrincipalId\s*\.Value\s*==\s*Guid\.Empty",
                RegexOptions.Singleline),
            source);

        Assert.DoesNotMatch(
            new Regex(
                @"ObservedServicePrincipalId\s*\.Value\s*!=\s*enrollment\s*\.ServicePrincipalId",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void
        Activation_endpoint_preserves_authenticated_configure_boundary()
    {
        var source =
            EndpointSource();

        Assert.Contains(
            "\"/{enrollmentId:guid}/activate\"",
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
            new Regex(
                @"ArtyPermissions\s*\.\s*ComplianceOperations\s*\.\s*Sources\s*\.\s*Configure",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void
        Activation_preserves_concurrency_transaction_and_state_boundaries()
    {
        var source =
            ActivationSource();

        foreach (
            var marker in
                new[]
                {
                    "ExpectedConcurrencyToken",
                    "BeginTransactionAsync",
                    "CommitAsync",
                    "RollbackAsync",
                    ".Submitted",
                    ".Validated",
                    ".Activated",
                    "IsCurrent",
                    "ConcurrencyToken"
                })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    private static string
        ActivationSource() =>
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceIntuneConnectionActivationTenantService.cs");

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