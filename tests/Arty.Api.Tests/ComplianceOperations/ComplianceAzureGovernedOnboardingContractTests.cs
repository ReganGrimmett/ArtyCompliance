using System.IO.Compression;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Endpoints;
using Arty.Api.Services.ComplianceOperations.Microsoft;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceAzureGovernedOnboardingContractTests
{
    [Fact]
    public void Azure_authority_is_read_only_and_reader_scoped()
    {
        Assert.Equal(
            "compliance.azure.arm",
            ComplianceAzureConnectionEnrollmentRules
                .ConnectionKey);

        Assert.Equal(
            "acdd72a7-3385-48ef-bd42-f606fba81ae7",
            ComplianceAzureConnectionEnrollmentRules
                .ReaderRoleDefinitionId);

        Assert.Equal(
            2,
            ComplianceAzureConnectionEnrollmentRules
                .RequiredActions
                .Count);

        Assert.DoesNotContain(
            ComplianceAzureConnectionEnrollmentRules
                .RequiredActions,
            value =>
                value.Contains(
                    "write",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Completion_contract_requires_runtime_rbac_evidence()
    {
        var properties =
            typeof(
                CompleteComplianceAzureConnectionEnrollmentRequest)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            "ObservedReaderRoleDefinitionId",
            properties);

        Assert.Contains(
            "SelectedSubscriptionIds",
            properties);

        Assert.Contains(
            "GrantedActions",
            properties);
    }

    [Fact]
    public void Enrollment_entity_contains_no_microsoft_secret_material()
    {
        var properties =
            typeof(
                ComplianceAzureConnectionEnrollment)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToArray();

        foreach (
            var forbidden in
                new[]
                {
                    "ClientSecret",
                    "CredentialReference",
                    "AccessToken",
                    "RefreshToken",
                    "PrivateKey",
                    "Password"
                })
        {
            Assert.DoesNotContain(
                properties,
                value =>
                    value.Contains(
                        forbidden,
                        StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Package_contains_the_three_governed_files()
    {
        var now =
            DateTime.UtcNow;

        var state =
            new ComplianceAzureConnectionEnrollmentState(
                EnrollmentId:
                    Guid.NewGuid(),
                TargetOrganizationId:
                    Guid.NewGuid(),
                ArtyInstanceId:
                    Guid.NewGuid(),
                ConnectorType:
                    "MicrosoftAzure",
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
                    "Commercial",
                RequiredActions:
                    ComplianceAzureConnectionEnrollmentRules
                        .RequiredActions,
                SelectedSubscriptionIds:
                    Array.Empty<Guid>(),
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
                ObservedServicePrincipalId:
                    null,
                ObservedReaderRoleDefinitionId:
                    null,
                AzureConnectionId:
                    null,
                AzureConnectionVersionId:
                    null,
                ConcurrencyToken:
                    Guid.NewGuid());

        var issue =
            new ComplianceAzureConnectionEnrollmentIssue(
                state,
                "temporary-capability",
                new string(
                    'b',
                    64),
                $"https://localhost:7058/api/organizations/{state.TargetOrganizationId:D}/compliance-operations/connections/azure/enrollments/{state.EnrollmentId:D}/complete");

        var package =
            new ComplianceAzureOnboardingPackageService()
                .Build(
                    issue);

        using var stream =
            new MemoryStream(
                package.Content);

        using var archive =
            new ZipArchive(
                stream,
                ZipArchiveMode.Read);

        Assert.Equal(
            new[]
            {
                "Connect-ArtyAzure.ps1",
                "README.txt",
                "arty-azure-enrollment.json"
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
    public void Azure_signing_authority_is_provider_specific()
    {
        Assert.Equal(
            "ComplianceOperations:AzureEnrollment:SigningSecretReference",
            ComplianceAzureConnectionEnrollmentSecurity
                .SecretReferenceConfigurationKey);
    }

    [Fact]
    public void Activation_requires_explicit_actor_target_concurrency()
    {
        var names =
            typeof(
                ActivateComplianceAzureConnectionEnrollmentCommand)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (
            var required in
                new[]
                {
                    "TargetOrganizationId",
                    "EnrollmentId",
                    "ExpectedConcurrencyToken",
                    "RequestedByUserId",
                    "ActorOrganizationId",
                    "AccessPath",
                    "AccessGrantId"
                })
        {
            Assert.Contains(
                required,
                names);
        }
    }
}