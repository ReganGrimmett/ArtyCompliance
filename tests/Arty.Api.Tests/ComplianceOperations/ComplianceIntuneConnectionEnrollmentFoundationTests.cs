using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceIntuneConnectionEnrollmentFoundationTests
{
    [Fact]
    public void
        Model_enforces_token_current_and_connection_version_invariants()
    {
        using var db =
            CreateTenantDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ComplianceIntuneConnectionEnrollment));

        Assert.NotNull(
            entity);

        Assert.Equal(
            "compliance_intune_connection_enrollments",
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
                        value =>
                            value.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ComplianceIntuneConnectionEnrollment
                                    .EnrollmentTokenSha256)
                        }));

        var current =
            Assert.Single(
                indexes,
                index =>
                    index.IsUnique &&
                    index.Properties
                        .Select(
                            value =>
                                value.Name)
                        .SequenceEqual(
                            new[]
                            {
                                nameof(
                                    ComplianceIntuneConnectionEnrollment
                                        .TargetOrganizationId),

                                nameof(
                                    ComplianceIntuneConnectionEnrollment
                                        .ConnectorType)
                            }));

        Assert.Contains(
            "IsCurrent",
            current.GetFilter(),
            StringComparison.Ordinal);

        var connectionVersionForeignKey =
            Assert.Single(
                entity.GetForeignKeys(),
                value =>
                    value.PrincipalEntityType.ClrType ==
                        typeof(
                            ArtimationConnectionVersion));

        Assert.Equal(
            new[]
            {
                nameof(
                    ComplianceIntuneConnectionEnrollment
                        .SourceConnectionVersionId),

                nameof(
                    ComplianceIntuneConnectionEnrollment
                        .SourceConnectionId)
            },
            connectionVersionForeignKey
                .Properties
                .Select(
                    value =>
                        value.Name)
                .ToArray());
    }

    [Fact]
    public void
        Permission_authority_is_exactly_managed_devices_read()
    {
        Assert.Equal(
            "DeviceManagementManagedDevices.Read.All",
            ComplianceIntuneConnectionEnrollmentRules
                .RequiredManagedDevicesPermission);
    }

    [Fact]
    public void
        Enrollment_state_and_issue_do_not_expose_microsoft_credentials()
    {
        var contractTypes =
            new[]
            {
                typeof(
                    ComplianceIntuneConnectionEnrollmentState),

                typeof(
                    ComplianceIntuneConnectionEnrollmentIssue)
            };

        foreach (var contractType in contractTypes)
        {
            var propertyNames =
                contractType
                    .GetProperties()
                    .Select(
                        value =>
                            value.Name)
                    .ToArray();

            Assert.DoesNotContain(
                propertyNames,
                value =>
                    value.Contains(
                        "ClientSecret",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "CredentialReference",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "Password",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "PrivateKey",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "AccessToken",
                        StringComparison.OrdinalIgnoreCase) ||
                    value.Contains(
                        "RefreshToken",
                        StringComparison.OrdinalIgnoreCase));
        }

        var persistedProperties =
            typeof(
                ComplianceIntuneConnectionEnrollment)
                .GetProperties()
                .Select(
                    value =>
                        value.Name)
                .ToArray();

        Assert.Contains(
            nameof(
                ComplianceIntuneConnectionEnrollment
                    .EnrollmentTokenSha256),
            persistedProperties);

        Assert.DoesNotContain(
            "EnrollmentToken",
            persistedProperties);
    }

    [Fact]
    public void
        Lifecycle_status_contract_preserves_governed_state_machine()
    {
        Assert.Equal(
            "Pending",
            ComplianceIntuneConnectionEnrollmentStatuses.Pending);

        Assert.Equal(
            "Submitted",
            ComplianceIntuneConnectionEnrollmentStatuses.Submitted);

        Assert.Equal(
            "Validated",
            ComplianceIntuneConnectionEnrollmentStatuses.Validated);

        Assert.Equal(
            "Activated",
            ComplianceIntuneConnectionEnrollmentStatuses.Activated);

        Assert.Equal(
            "Expired",
            ComplianceIntuneConnectionEnrollmentStatuses.Expired);

        Assert.Equal(
            "Revoked",
            ComplianceIntuneConnectionEnrollmentStatuses.Revoked);

        Assert.Equal(
            "Failed",
            ComplianceIntuneConnectionEnrollmentStatuses.Failed);
    }

    private static TenantDbContext
        CreateTenantDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}