using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class ArtifactTypeGeneratedIdentityTests
{
    [Fact]
    public async Task
        PublicCreate_GeneratesStableKey_AndImplicitOrganizationScope()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ArtifactTypeTenantService(
                db);

        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    target,
                    "Network Diagram",
                    "Current network topology.",
                    DirectActor(
                        target)));

        Assert.Equal(
            "network-diagram",
            created.StableKey);

        Assert.Equal(
            ArtifactTypeScopes.Organization,
            created.Scope);

        Assert.Equal(
            target,
            created.OwnerOrganizationId);

        Assert.Equal(
            target,
            created.TargetOrganizationId);

        Assert.Contains(
            "StableKeyGeneratedByServer",
            (
                await db.ArtifactTypeAuditEvents
                    .SingleAsync()
            ).MetadataJson);
    }

    [Fact]
    public async Task
        SlugCollision_GeneratesDeterministicOrdinalSuffix()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ArtifactTypeTenantService(
                db);

        var first =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    target,
                    "Network Diagram",
                    null,
                    DirectActor(
                        target)));

        var second =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    target,
                    "Network-Diagram",
                    null,
                    DirectActor(
                        target)));

        Assert.Equal(
            "network-diagram",
            first.StableKey);

        Assert.Equal(
            "network-diagram-2",
            second.StableKey);
    }

    [Fact]
    public async Task
        DuplicateName_IsRejected_EvenWhenPriorTypeIsInactive()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var service =
            new ArtifactTypeTenantService(
                db);

        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    target,
                    "Access Review",
                    null,
                    actor));

        _ =
            await service.SetActiveAsync(
                new SetArtifactTypeActiveCommand(
                    target,
                    created.Id,
                    created.ConcurrencyToken,
                    false,
                    actor));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactTypeValidationException>(
                () =>
                    service.CreateAsync(
                        new CreateArtifactTypeCommand(
                            target,
                            "Access Review",
                            null,
                            actor)));

        Assert.Equal(
            "artifact_type.name_conflict",
            exception.Code);

        Assert.Single(
            db.ArtifactTypeDefinitions);
    }

    [Fact]
    public async Task
        ExternalGrant_CannotCreateArtifactType()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ArtifactTypeTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactTypeValidationException>(
                () =>
                    service.CreateAsync(
                        new CreateArtifactTypeCommand(
                            target,
                            "External Type",
                            null,
                            ExternalActor(
                                target))));

        Assert.Equal(
            "artifact_type.external_grant_denied",
            exception.Code);

        Assert.Empty(
            db.ArtifactTypeDefinitions);
    }

    [Fact]
    public async Task
        GeneratedStableKey_IsImmediatelyAvailableForArtifactSelection()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new ArtifactTypeTenantService(
                db);

        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    target,
                    "Configuration Export",
                    null,
                    DirectActor(
                        target)));

        var available =
            await service.RequireActiveStableKeyAsync(
                target,
                created.StableKey);

        Assert.Equal(
            created.Id,
            available.Id);

        Assert.Equal(
            "configuration-export",
            available.StableKey);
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