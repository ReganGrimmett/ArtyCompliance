using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsSettingsPhaseCClosureTests
{
    [Fact]
    public void UserClassificationKeys_AreCanonical()
    {
        Assert.Equal(
            new[]
            {
                "CUI",
                "SPA",
                "CRMA",
                "OOS",
                "Unclassified"
            },
            ComplianceUserClassificationKeys.All);

        Assert.True(
            ComplianceUserClassificationKeys.IsOutOfScope(
                "OOS"));

        Assert.False(
            ComplianceUserClassificationKeys.IsSupported(
                "SA"));
    }

    [Fact]
    public void DeviceClassificationKeys_AreCanonical()
    {
        Assert.Equal(
            new[]
            {
                "CUI",
                "SPA",
                "CRMA",
                "SA",
                "OT",
                "GFE",
                "OOS",
                "Unclassified"
            },
            ComplianceDeviceClassificationKeys.All);

        Assert.True(
            ComplianceDeviceClassificationKeys.IsOutOfScope(
                "OOS"));

        Assert.True(
            ComplianceDeviceClassificationKeys.IsSupported(
                "GFE"));
    }

    [Fact]
    public void DataSourceDefaults_DoNotInventStaleThreshold()
    {
        var configuration =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources)
                .Deserialize<ComplianceDataSourcesConfiguration>(
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions)!;

        Assert.Equal(
            new[]
            {
                "Entra",
                "Intune",
                "Defender",
                "Azure",
                "SharePoint"
            },
            configuration.Sources
                .Select(
                    value =>
                        value.SourceKey));

        Assert.All(
            configuration.Sources,
            source =>
                Assert.Null(
                    source.StaleAfterHours));
    }

    [Fact]
    public void AssessmentIntegration_DefaultsToManual()
    {
        var configuration =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys
                        .AssessmentIntegration)
                .Deserialize<
                    ComplianceAssessmentIntegrationConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)!;

        Assert.Equal(
            "Manual",
            configuration.Mode);
    }

    [Fact]
    public void SettingsChangedEvent_ModelIsDurableAndUniquelyVersioned()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ComplianceOperationsSettingsChangedEvent));

        Assert.NotNull(
            entity);

        var versionIndex =
            Assert.Single(
                entity!.GetIndexes(),
                index =>
                    index.Properties
                        .Select(
                            property =>
                                property.Name)
                        .SequenceEqual(
                            new[]
                            {
                                nameof(
                                    ComplianceOperationsSettingsChangedEvent
                                        .TargetOrganizationId),
                                nameof(
                                    ComplianceOperationsSettingsChangedEvent
                                        .SectionKey),
                                nameof(
                                    ComplianceOperationsSettingsChangedEvent
                                        .SettingsVersion)
                            }));

        Assert.True(
            versionIndex.IsUnique);
    }

    [Fact]
    public async Task FirstPersistence_WritesDurableChangedEvent()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var service =
            new ComplianceOperationsSettingsTenantService(
                db);

        var firstJson =
            InactivityJson(
                userDays: 10,
                deviceDays: 20);

        var result =
            await service.SaveSectionAsync(
                organizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                "Inactivity Rules",
                firstJson,
                expectedConcurrencyToken: null,
                actor);

        Assert.Equal(
            1,
            result.Version);

        var changed =
            Assert.Single(
                await db
                    .Set<
                        ComplianceOperationsSettingsChangedEvent>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsSettingsEventNames
                .SettingsChanged,
            changed.EventName);

        Assert.Equal(
            ComplianceOperationsSettingsChangeKinds
                .Created,
            changed.ChangeKind);

        Assert.Equal(
            organizationId,
            changed.TargetOrganizationId);

        Assert.Equal(
            ComplianceOperationsSettingsSectionKeys
                .InactivityRules,
            changed.SectionKey);

        Assert.Equal(
            1,
            changed.SettingsVersion);

        Assert.Equal(
            actor.UserId,
            changed.UserId);

        Assert.Equal(
            actor.ActorOrganizationId,
            changed.ActorOrganizationId);

        Assert.True(
            JsonSemanticallyEquals(
                ComplianceOperationsSettingsDefaults
                    .GetConfigurationJson(
                        ComplianceOperationsSettingsSectionKeys
                            .InactivityRules),
                changed.BeforeJson));

        Assert.True(
            JsonSemanticallyEquals(
                firstJson,
                changed.AfterJson));
    }

    [Fact]
    public async Task PersistedNoOp_DoesNotAppendChangedEvent()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var service =
            new ComplianceOperationsSettingsTenantService(
                db);

        var firstJson =
            InactivityJson(
                userDays: 10,
                deviceDays: 20);

        var first =
            await service.SaveSectionAsync(
                organizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                "Inactivity Rules",
                firstJson,
                expectedConcurrencyToken: null,
                actor);

        db.ChangeTracker.Clear();

        var noOp =
            await service.SaveSectionAsync(
                organizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                "Inactivity Rules",
                firstJson,
                first.ConcurrencyToken,
                actor);

        Assert.Equal(
            1,
            noOp.Version);

        Assert.Equal(
            first.ConcurrencyToken,
            noOp.ConcurrencyToken);

        Assert.Equal(
            1,
            await db
                .Set<
                    ComplianceOperationsSettingsChangedEvent>()
                .CountAsync());

        Assert.Equal(
            1,
            await db
                .Set<
                    ComplianceOperationsSettingsAuditEvent>()
                .CountAsync());
    }

    [Fact]
    public async Task UpdateAndStaleToken_ProduceExactlyTwoDurableEvents()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var service =
            new ComplianceOperationsSettingsTenantService(
                db);

        var firstJson =
            InactivityJson(
                userDays: 10,
                deviceDays: 20);

        var secondJson =
            InactivityJson(
                userDays: 11,
                deviceDays: 20);

        var staleJson =
            InactivityJson(
                userDays: 12,
                deviceDays: 20);

        var first =
            await service.SaveSectionAsync(
                organizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                "Inactivity Rules",
                firstJson,
                expectedConcurrencyToken: null,
                actor);

        db.ChangeTracker.Clear();

        var second =
            await service.SaveSectionAsync(
                organizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                "Inactivity Rules",
                secondJson,
                first.ConcurrencyToken,
                actor);

        Assert.Equal(
            2,
            second.Version);

        Assert.NotEqual(
            first.ConcurrencyToken,
            second.ConcurrencyToken);

        db.ChangeTracker.Clear();

        await Assert.ThrowsAsync<
            ComplianceOperationsSettingsTenantConcurrencyException>(
                () =>
                    service.SaveSectionAsync(
                        organizationId,
                        ComplianceOperationsSettingsSectionKeys
                            .InactivityRules,
                        "Inactivity Rules",
                        staleJson,
                        first.ConcurrencyToken,
                        actor));

        db.ChangeTracker.Clear();

        var events =
            await db
                .Set<
                    ComplianceOperationsSettingsChangedEvent>()
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.SettingsVersion)
                .ToArrayAsync();

        Assert.Equal(
            2,
            events.Length);

        Assert.Equal(
            new[]
            {
                1,
                2
            },
            events.Select(
                value =>
                    value.SettingsVersion));

        Assert.Equal(
            ComplianceOperationsSettingsChangeKinds.Created,
            events[0].ChangeKind);

        Assert.Equal(
            ComplianceOperationsSettingsChangeKinds.Updated,
            events[1].ChangeKind);

        Assert.True(
            JsonSemanticallyEquals(
                firstJson,
                events[1].BeforeJson));

        Assert.True(
            JsonSemanticallyEquals(
                secondJson,
                events[1].AfterJson));

        Assert.Equal(
            2,
            await db
                .Set<
                    ComplianceOperationsSettingsAuditEvent>()
                .CountAsync());

        var current =
            await service.GetSectionAsync(
                organizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                "Inactivity Rules");

        Assert.Equal(
            2,
            current.Version);

        Assert.Equal(
            second.ConcurrencyToken,
            current.ConcurrencyToken);

        Assert.True(
            JsonSemanticallyEquals(
                secondJson,
                current.Configuration.GetRawText()));
    }

    private static ComplianceOperationsSettingsActor Actor(
        Guid organizationId) =>
        new(
            UserId:
                Guid.NewGuid(),

            ActorOrganizationId:
                organizationId,

            AccessPath:
                "Direct",

            Designation:
                "PhaseCClosureTest",

            AccessGrantId:
                null);

    private static string InactivityJson(
        int userDays,
        int deviceDays)
    {
        var element =
            JsonSerializer.SerializeToElement(
                new ComplianceInactivityRulesConfiguration
                {
                    UserInactiveDays =
                        userDays,

                    DeviceInactiveDays =
                        deviceDays,

                    RequireReview =
                        true,

                    ExcludedCanonicalUserIds =
                        [],

                    ExcludedCanonicalDeviceIds =
                        [],

                    ExcludedAccountReviewRecurrenceRule =
                        null
                },
                ComplianceOperationsSettingsDefaults
                    .JsonOptions);

        return ComplianceOperationsSettingsSchema
            .Normalize(
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                element)
            .ConfigurationJson;
    }

    private static bool JsonSemanticallyEquals(
        string leftJson,
        string rightJson)
    {
        using var left =
            JsonDocument.Parse(
                leftJson);

        using var right =
            JsonDocument.Parse(
                rightJson);

        return JsonElement.DeepEquals(
            left.RootElement,
            right.RootElement);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}