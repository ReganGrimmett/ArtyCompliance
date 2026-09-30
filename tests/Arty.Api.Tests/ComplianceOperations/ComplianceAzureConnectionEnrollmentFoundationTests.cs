using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceAzureConnectionEnrollmentFoundationTests
{
    [Fact]
    public void
        Model_enforces_token_current_and_source_version_invariants()
    {
        using var db =
            CreateTenantDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ComplianceAzureConnectionEnrollment));

        Assert.NotNull(
            entity);

        Assert.Equal(
            "compliance_azure_connection_enrollments",
            entity!.GetTableName());

        var indexes =
            entity.GetIndexes()
                .ToArray();

        Assert.Contains(
            indexes,
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ComplianceAzureConnectionEnrollment
                                    .EnrollmentTokenSha256)
                        }));

        var current =
            Assert.Single(
                indexes,
                index =>
                    index.IsUnique &&
                    index.Properties
                        .Select(
                            property =>
                                property.Name)
                        .SequenceEqual(
                            new[]
                            {
                                nameof(
                                    ComplianceAzureConnectionEnrollment
                                        .TargetOrganizationId),

                                nameof(
                                    ComplianceAzureConnectionEnrollment
                                        .ConnectorType)
                            }));

        Assert.Contains(
            "IsCurrent",
            current.GetFilter(),
            StringComparison.Ordinal);

        var sourceVersionForeignKey =
            Assert.Single(
                entity.GetForeignKeys(),
                foreignKey =>
                    foreignKey.PrincipalEntityType.ClrType ==
                        typeof(
                            ArtimationConnectionVersion));

        Assert.Equal(
            new[]
            {
                nameof(
                    ComplianceAzureConnectionEnrollment
                        .SourceConnectionVersionId),

                nameof(
                    ComplianceAzureConnectionEnrollment
                        .SourceConnectionId)
            },
            sourceVersionForeignKey
                .Properties
                .Select(
                    property =>
                        property.Name)
                .ToArray());
    }

    [Fact]
    public void
        Runtime_authority_is_explicit_read_only_azure_scope()
    {
        Assert.Equal(
            "MicrosoftAzure",
            ComplianceAzureConnectionEnrollmentRules
                .ConnectorType);

        Assert.Equal(
            "compliance.azure.arm",
            ComplianceAzureConnectionEnrollmentRules
                .ConnectionKey);

        Assert.Equal(
            "Microsoft.Resources/subscriptions/resources/read",
            ComplianceAzureConnectionEnrollmentRules
                .RequiredResourceReadAction);

        Assert.Equal(
            "Microsoft.Authorization/roleAssignments/read",
            ComplianceAzureConnectionEnrollmentRules
                .RequiredRoleAssignmentsReadAction);

        Assert.Equal(
            new[]
            {
                "Microsoft.Authorization/roleAssignments/read",
                "Microsoft.Resources/subscriptions/resources/read"
            },
            ComplianceAzureConnectionEnrollmentRules
                .RequiredActions
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray());

        Assert.Equal(
            "acdd72a7-3385-48ef-bd42-f606fba81ae7",
            ComplianceAzureConnectionEnrollmentRules
                .ReaderRoleDefinitionId);

        Assert.Equal(
            250,
            ComplianceAzureConnectionEnrollmentRules
                .MaximumSubscriptions);
    }

    [Fact]
    public void
        Enrollment_persistence_contains_no_microsoft_credential_material()
    {
        var propertyNames =
            typeof(
                ComplianceAzureConnectionEnrollment)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToArray();

        foreach (
            var forbidden in
                new[]
                {
                    "ClientSecret",
                    "CredentialReference",
                    "Password",
                    "PrivateKey",
                    "AccessToken",
                    "RefreshToken"
                })
        {
            Assert.DoesNotContain(
                propertyNames,
                property =>
                    property.Contains(
                        forbidden,
                        StringComparison.OrdinalIgnoreCase));
        }

        Assert.Contains(
            nameof(
                ComplianceAzureConnectionEnrollment
                    .EnrollmentTokenSha256),
            propertyNames);
    }

    [Fact]
    public void
        Lifecycle_and_subscription_fields_are_first_class()
    {
        var properties =
            typeof(
                ComplianceAzureConnectionEnrollment)
                .GetProperties()
                .Select(
                    property =>
                        property.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            nameof(
                ComplianceAzureConnectionEnrollment
                    .SelectedSubscriptionIdsJson),
            properties);

        Assert.Contains(
            nameof(
                ComplianceAzureConnectionEnrollment
                    .ObservedServicePrincipalId),
            properties);

        Assert.Contains(
            nameof(
                ComplianceAzureConnectionEnrollment
                    .ObservedReaderRoleDefinitionId),
            properties);

        Assert.Contains(
            nameof(
                ComplianceAzureConnectionEnrollment
                    .AzureConnectionId),
            properties);

        Assert.Contains(
            nameof(
                ComplianceAzureConnectionEnrollment
                    .AzureConnectionVersionId),
            properties);

        Assert.Contains(
            nameof(
                ComplianceAzureConnectionEnrollment
                    .ConcurrencyToken),
            properties);
    }

    private static TenantDbContext
        CreateTenantDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}