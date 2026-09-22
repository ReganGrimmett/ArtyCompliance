using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsBatchDSourceMetadataTests
{
    [Fact]
    public async Task Lean_user_delta_preserves_enriched_license_metadata()
    {
        await using var db =
            CreateDb();

        var service =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        var target =
            Guid.NewGuid();

        const string authority =
            "tenant-license-metadata";

        const string sourceUserId =
            "user-license-preservation";

        const string skuId =
            "11111111-1111-1111-1111-111111111111";

        _ =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    authority,
                    ComplianceOperationsSourceObjectKinds.User,
                    sourceUserId,
                    "license-rich-1",
                    JsonSerializer.Serialize(
                        new ComplianceUserObservationPayload
                        {
                            DisplayName =
                                "License Metadata User",

                            UserPrincipalName =
                                "license-metadata@example.test",

                            UserType =
                                "Member",

                            Status =
                                "Enabled",

                            Licenses =
                            [
                                new()
                                {
                                    SourceLicenseId =
                                        skuId,

                                    SkuId =
                                        skuId,

                                    SkuPartNumber =
                                        "M365_BUSINESS_PREMIUM",

                                    DisplayName =
                                        "M365_BUSINESS_PREMIUM",

                                    State =
                                        "Assigned"
                                }
                            ]
                        })));

        _ =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    authority,
                    ComplianceOperationsSourceObjectKinds.User,
                    sourceUserId,
                    "license-lean-2",
                    JsonSerializer.Serialize(
                        new ComplianceUserObservationPayload
                        {
                            DisplayName =
                                "License Metadata User",

                            UserPrincipalName =
                                "license-metadata@example.test",

                            UserType =
                                "Member",

                            Status =
                                "Enabled",

                            Licenses =
                            [
                                new()
                                {
                                    SourceLicenseId =
                                        skuId,

                                    SkuId =
                                        skuId,

                                    State =
                                        "Assigned"
                                }
                            ]
                        })));

        var license =
            Assert.Single(
                await db
                    .Set<ComplianceUserLicense>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            skuId,
            license.SkuId);

        Assert.Equal(
            "M365_BUSINESS_PREMIUM",
            license.SkuPartNumber);

        Assert.Equal(
            "M365_BUSINESS_PREMIUM",
            license.DisplayName);

        Assert.True(
            license.IsCurrent);
    }

    [Fact]
    public void Role_and_software_identity_contracts_remain_canonical()
    {
        var entra =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceEntraCollectors.cs");

        Assert.Contains(
            "roleDefinition($select=id,displayName,templateId)",
            entra,
            StringComparison.Ordinal);

        Assert.Contains(
            "roleDefinitionSnapshot.DisplayName",
            entra,
            StringComparison.Ordinal);

        Assert.Contains(
            "/v1.0/subscribedSkus?$select=id,skuId,skuPartNumber",
            entra,
            StringComparison.Ordinal);

        var intune =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceIntuneCollectors.cs");

        Assert.Contains(
            "ComplianceMicrosoftSoftwareIdentity",
            intune,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ProductKey(",
            intune,
            StringComparison.Ordinal);

        Assert.Contains(
            ".SoftwareProduct",
            intune,
            StringComparison.Ordinal);

        Assert.Contains(
            ".SoftwareVersion",
            intune,
            StringComparison.Ordinal);

        Assert.Contains(
            ".SoftwareInstallation",
            intune,
            StringComparison.Ordinal);

        var ingestion =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.RemainingProjections.cs");

        Assert.Contains(
            "value.NormalizedKey ==",
            ingestion,
            StringComparison.Ordinal);

        Assert.Contains(
            "targetOrganizationId &&",
            ingestion,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Defender_and_SharePoint_remain_bounded_snapshot_sources()
    {
        var defender =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceDefenderCollectors.cs");

        Assert.Contains(
            "ComplianceDefenderMachinesCollector",
            defender,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceObjectKinds",
            defender,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Device",
            defender,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ComplianceDefenderSoftwareCollector",
            defender,
            StringComparison.Ordinal);

        var sharePoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceSharePointRuntimeContracts.cs");

        Assert.Contains(
            "Sites.Selected",
            sharePoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuildSiteGrantPermissionsUri",
            sharePoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuildLibraryPermissionsUri",
            sharePoint,
            StringComparison.Ordinal);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240obr28-" +
                    Guid.NewGuid().ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        parts)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository source file could not be located.");
    }
}
