using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    ArtifactApplicabilityConfigurationTenantServiceTests
{
    [Fact]
    public async Task
        DefinitionCreate_GeneratesIdentityAndAudit()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var created =
            await service.CreateDefinitionAsync(
                new(
                    target,
                    "Operating System",
                    "Operating system applicability.",
                    ArtifactApplicabilitySelectionModes.Multiple,
                    10,
                    DirectActor(
                        target)));

        Assert.Equal(
            "operating-system",
            created.StableKey);

        Assert.Equal(
            target,
            created.TargetOrganizationId);

        Assert.Equal(
            ArtifactApplicabilitySelectionModes.Multiple,
            created.SelectionMode);

        Assert.True(
            created.IsActive);

        Assert.False(
            created.IsArchived);

        Assert.Single(
            db.ArtifactApplicabilityConfigurationAuditEvents);
    }

    [Fact]
    public async Task
        DefinitionSlugCollision_UsesOrdinalSuffix()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var first =
            await service.CreateDefinitionAsync(
                new(
                    target,
                    "Device Type",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    DirectActor(
                        target)));

        var second =
            await service.CreateDefinitionAsync(
                new(
                    target,
                    "Device-Type",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    10,
                    DirectActor(
                        target)));

        Assert.Equal(
            "device-type",
            first.StableKey);

        Assert.Equal(
            "device-type-2",
            second.StableKey);
    }

    [Fact]
    public async Task
        DuplicateDefinitionName_IsReservedAcrossLifecycle()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var created =
            await service.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        _ =
            await service.UpdateDefinitionAsync(
                new(
                    target,
                    created.Id,
                    created.ConcurrencyToken,
                    created.Name,
                    created.Description,
                    created.SelectionMode,
                    created.DisplayOrder,
                    false,
                    true,
                    actor));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactApplicabilityConfigurationValidationException>(
                () =>
                    service.CreateDefinitionAsync(
                        new(
                            target,
                            "Environment",
                            null,
                            ArtifactApplicabilitySelectionModes.Single,
                            10,
                            actor)));

        Assert.Equal(
            "artifact_applicability_definition.name_conflict",
            exception.Code);
    }

    [Fact]
    public async Task
        ValueCreate_GeneratesDefinitionScopedCollisionSafeIdentity()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var definition =
            await service.CreateDefinitionAsync(
                new(
                    target,
                    "Operating System",
                    null,
                    ArtifactApplicabilitySelectionModes.Multiple,
                    0,
                    actor));

        var first =
            await service.CreateValueAsync(
                new(
                    target,
                    definition.Id,
                    "Windows Server",
                    null,
                    0,
                    actor));

        var second =
            await service.CreateValueAsync(
                new(
                    target,
                    definition.Id,
                    "Windows-Server",
                    null,
                    10,
                    actor));

        Assert.Equal(
            "windows-server",
            first.StableKey);

        Assert.Equal(
            "windows-server-2",
            second.StableKey);
    }

    [Fact]
    public async Task
        ArchivedValue_IsForcedInactive_AndStableIdentityPersists()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var definition =
            await service.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var value =
            await service.CreateValueAsync(
                new(
                    target,
                    definition.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var updated =
            await service.UpdateValueAsync(
                new(
                    target,
                    definition.Id,
                    value.Id,
                    value.ConcurrencyToken,
                    "Production",
                    null,
                    0,
                    true,
                    true,
                    actor));

        Assert.True(
            updated.IsArchived);

        Assert.False(
            updated.IsActive);

        Assert.Equal(
            value.StableKey,
            updated.StableKey);
    }

    [Fact]
    public async Task
        StaleDefinitionConcurrency_IsRejected()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var created =
            await service.CreateDefinitionAsync(
                new(
                    target,
                    "Device Type",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        _ =
            await service.UpdateDefinitionAsync(
                new(
                    target,
                    created.Id,
                    created.ConcurrencyToken,
                    "Device Category",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    true,
                    false,
                    actor));

        await Assert.ThrowsAsync<
            ArtifactApplicabilityConfigurationConcurrencyException>(
            () =>
                service.UpdateDefinitionAsync(
                    new(
                        target,
                        created.Id,
                        created.ConcurrencyToken,
                        "Stale Change",
                        null,
                        ArtifactApplicabilitySelectionModes.Single,
                        0,
                        true,
                        false,
                        actor)));
    }

    [Fact]
    public async Task
        ConfigurationList_IsTenantIsolated()
    {
        await using var db =
            CreateDb();

        var firstTarget =
            Guid.NewGuid();

        var secondTarget =
            Guid.NewGuid();

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        _ =
            await service.CreateDefinitionAsync(
                new(
                    firstTarget,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    DirectActor(
                        firstTarget)));

        var secondTargetValues =
            await service.ListAsync(
                secondTarget,
                includeInactive:
                    true,
                includeArchived:
                    true);

        Assert.Empty(
            secondTargetValues);
    }

    [Fact]
    public async Task
        ExternalGrant_CannotMutateConfiguration()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactApplicabilityConfigurationValidationException>(
                () =>
                    service.CreateDefinitionAsync(
                        new(
                            target,
                            "Environment",
                            null,
                            ArtifactApplicabilitySelectionModes.Single,
                            0,
                            ExternalActor(
                                target))));

        Assert.Equal(
            "artifact_applicability_configuration.external_grant_denied",
            exception.Code);
    }

    private static DefinitionActorContext
        DirectActor(
            Guid organizationId)
    {
        return new(
            Guid.NewGuid(),
            organizationId,
            "DirectMember",
            null,
            null);
    }

    private static DefinitionActorContext
        ExternalActor(
            Guid organizationId)
    {
        return new(
            Guid.NewGuid(),
            organizationId,
            "ExternalGrant",
            "Reviewer",
            Guid.NewGuid());
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new(
            options);
    }
}