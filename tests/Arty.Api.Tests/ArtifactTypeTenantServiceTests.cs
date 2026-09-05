using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Microsoft.EntityFrameworkCore;
using Xunit;


namespace Arty.Api.Tests;


public sealed class ArtifactTypeTenantServiceTests
{
    [Fact]
    public async Task
        OrganizationType_Create_PreservesTargetOwnershipAndAudit()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                targetOrganizationId);

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    targetOrganizationId,
                    ArtifactTypeScopes.Organization,
                    "access-review",
                    "Access Review",
                    "Quarterly access review evidence.",
                    actor));


        Assert.NotEqual(
            Guid.Empty,
            created.Id);

        Assert.Equal(
            targetOrganizationId,
            created.TargetOrganizationId);

        Assert.Equal(
            targetOrganizationId,
            created.OwnerOrganizationId);

        Assert.Equal(
            ArtifactTypeScopes.Organization,
            created.Scope);

        Assert.Equal(
            "access-review",
            created.StableKey);

        Assert.Equal(
            "Access Review",
            created.Name);

        Assert.True(
            created.IsActive);

        Assert.NotEqual(
            Guid.Empty,
            created.ConcurrencyToken);


        var audit =
            await db.ArtifactTypeAuditEvents
                .SingleAsync();


        Assert.Equal(
            "artifact_type.created",
            audit.EventType);

        Assert.Equal(
            targetOrganizationId,
            audit.TargetOrganizationId);

        Assert.Equal(
            created.Id,
            audit.ArtifactTypeDefinitionId);

        Assert.Equal(
            actor.UserId!.Value,
            audit.UserId);

        Assert.Equal(
            targetOrganizationId,
            audit.ActorOrganizationId);

        Assert.Equal(
            "DirectMember",
            audit.AccessPath);

        Assert.Contains(
            "access-review",
            audit.MetadataJson);
    }


    [Fact]
    public async Task
        ProviderType_Create_RequiresDelegatedProviderContext()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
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
                            targetOrganizationId,
                            ArtifactTypeScopes.Provider,
                            "provider-review",
                            "Provider Review",
                            null,
                            DirectActor(
                                targetOrganizationId))));


        Assert.Equal(
            "artifact_type.provider_context_required",
            exception.Code);

        Assert.Empty(
            db.ArtifactTypeDefinitions);

        Assert.Empty(
            db.ArtifactTypeAuditEvents);
    }


    [Fact]
    public async Task
        ProviderType_Create_PreservesProviderOwnershipAndAuditAttribution()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var providerOrganizationId =
            Guid.NewGuid();

        var actor =
            ProviderActor(
                providerOrganizationId);

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    targetOrganizationId,
                    ArtifactTypeScopes.Provider,
                    "provider-evidence",
                    "Provider Evidence",
                    "Provider-authored evidence category.",
                    actor));


        Assert.Equal(
            targetOrganizationId,
            created.TargetOrganizationId);

        Assert.Equal(
            providerOrganizationId,
            created.OwnerOrganizationId);

        Assert.Equal(
            ArtifactTypeScopes.Provider,
            created.Scope);


        var audit =
            await db.ArtifactTypeAuditEvents
                .SingleAsync();


        Assert.Equal(
            targetOrganizationId,
            audit.TargetOrganizationId);

        Assert.Equal(
            providerOrganizationId,
            audit.ActorOrganizationId);

        Assert.Equal(
            "ProviderDelegated",
            audit.AccessPath);

        Assert.Equal(
            actor.AccessGrantId,
            audit.AccessGrantId);
    }


    [Fact]
    public async Task
        DuplicateStableKey_RemainsReservedAfterDeactivation()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                targetOrganizationId);

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    targetOrganizationId,
                    ArtifactTypeScopes.Organization,
                    "security-export",
                    "Security Export",
                    null,
                    actor));


        _ =
            await service.SetActiveAsync(
                new SetArtifactTypeActiveCommand(
                    targetOrganizationId,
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
                            targetOrganizationId,
                            ArtifactTypeScopes.Organization,
                            "security-export",
                            "Replacement Security Export",
                            null,
                            actor)));


        Assert.Equal(
            "artifact_type.stable_key_conflict",
            exception.Code);

        Assert.Single(
            db.ArtifactTypeDefinitions);
    }


    [Fact]
    public async Task
        SameStableKey_IsScopedToTargetOrganization()
    {
        await using var db =
            CreateDb();

        var firstTarget =
            Guid.NewGuid();

        var secondTarget =
            Guid.NewGuid();

        var service =
            new ArtifactTypeTenantService(
                db);


        var first =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    firstTarget,
                    ArtifactTypeScopes.Organization,
                    "configuration-export",
                    "Configuration Export",
                    null,
                    DirectActor(
                        firstTarget)));


        var second =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    secondTarget,
                    ArtifactTypeScopes.Organization,
                    "configuration-export",
                    "Configuration Export",
                    null,
                    DirectActor(
                        secondTarget)));


        Assert.NotEqual(
            first.Id,
            second.Id);

        Assert.Equal(
            first.StableKey,
            second.StableKey);

        Assert.Equal(
            2,
            await db.ArtifactTypeDefinitions
                .CountAsync());
    }


    [Fact]
    public async Task
        Update_PreservesStableIdentityAndAdvancesConcurrency()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                targetOrganizationId);

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    targetOrganizationId,
                    ArtifactTypeScopes.Organization,
                    "identity-report",
                    "Identity Report",
                    "Initial description.",
                    actor));


        var updated =
            await service.UpdateAsync(
                new UpdateArtifactTypeCommand(
                    targetOrganizationId,
                    created.Id,
                    created.ConcurrencyToken,
                    "Identity and Access Report",
                    "Updated description.",
                    actor));


        Assert.Equal(
            created.Id,
            updated.Id);

        Assert.Equal(
            created.TargetOrganizationId,
            updated.TargetOrganizationId);

        Assert.Equal(
            created.OwnerOrganizationId,
            updated.OwnerOrganizationId);

        Assert.Equal(
            created.Scope,
            updated.Scope);

        Assert.Equal(
            created.StableKey,
            updated.StableKey);

        Assert.Equal(
            "Identity and Access Report",
            updated.Name);

        Assert.Equal(
            "Updated description.",
            updated.Description);

        Assert.NotEqual(
            created.ConcurrencyToken,
            updated.ConcurrencyToken);


        Assert.Equal(
            2,
            await db.ArtifactTypeAuditEvents
                .CountAsync());

        Assert.Contains(
            db.ArtifactTypeAuditEvents,
            x =>
                x.EventType ==
                    "artifact_type.updated");
    }


    [Fact]
    public async Task
        Update_WithStaleConcurrencyToken_IsRejected()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                targetOrganizationId);

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    targetOrganizationId,
                    ArtifactTypeScopes.Organization,
                    "network-report",
                    "Network Report",
                    null,
                    actor));


        _ =
            await service.UpdateAsync(
                new UpdateArtifactTypeCommand(
                    targetOrganizationId,
                    created.Id,
                    created.ConcurrencyToken,
                    "Network Configuration Report",
                    null,
                    actor));


        await Assert.ThrowsAsync<
            ArtifactTypeConcurrencyException>(
            () =>
                service.UpdateAsync(
                    new UpdateArtifactTypeCommand(
                        targetOrganizationId,
                        created.Id,
                        created.ConcurrencyToken,
                        "Stale Update",
                        null,
                        actor)));
    }


    [Fact]
    public async Task
        ProviderOwnedType_CannotBeMutatedByDifferentProvider()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var owningProviderId =
            Guid.NewGuid();

        var otherProviderId =
            Guid.NewGuid();

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    targetOrganizationId,
                    ArtifactTypeScopes.Provider,
                    "provider-methodology",
                    "Provider Methodology",
                    null,
                    ProviderActor(
                        owningProviderId)));


        var exception =
            await Assert.ThrowsAsync<
                ArtifactTypeValidationException>(
                () =>
                    service.UpdateAsync(
                        new UpdateArtifactTypeCommand(
                            targetOrganizationId,
                            created.Id,
                            created.ConcurrencyToken,
                            "Unauthorized Change",
                            null,
                            ProviderActor(
                                otherProviderId))));


        Assert.Equal(
            "artifact_type.provider_owner_mismatch",
            exception.Code);


        var persisted =
            await db.ArtifactTypeDefinitions
                .SingleAsync();


        Assert.Equal(
            owningProviderId,
            persisted.OwnerOrganizationId);

        Assert.Equal(
            "Provider Methodology",
            persisted.Name);
    }


    [Fact]
    public async Task
        Deactivate_RemovesTypeFromActiveSelection_AndReactivateRestoresIt()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                targetOrganizationId);

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    targetOrganizationId,
                    ArtifactTypeScopes.Organization,
                    "policy-export",
                    "Policy Export",
                    null,
                    actor));


        var deactivated =
            await service.SetActiveAsync(
                new SetArtifactTypeActiveCommand(
                    targetOrganizationId,
                    created.Id,
                    created.ConcurrencyToken,
                    false,
                    actor));


        Assert.False(
            deactivated.IsActive);


        var active =
            await service.ListAsync(
                targetOrganizationId);


        Assert.Empty(
            active);


        var all =
            await service.ListAsync(
                targetOrganizationId,
                includeInactive: true);


        Assert.Single(
            all);

        Assert.False(
            all[0].IsActive);


        var unavailable =
            await Assert.ThrowsAsync<
                ArtifactTypeValidationException>(
                () =>
                    service.RequireActiveStableKeyAsync(
                        targetOrganizationId,
                        created.StableKey));


        Assert.Equal(
            "artifact_type.not_available",
            unavailable.Code);


        var reactivated =
            await service.SetActiveAsync(
                new SetArtifactTypeActiveCommand(
                    targetOrganizationId,
                    created.Id,
                    deactivated.ConcurrencyToken,
                    true,
                    actor));


        Assert.True(
            reactivated.IsActive);


        var available =
            await service.RequireActiveStableKeyAsync(
                targetOrganizationId,
                created.StableKey);


        Assert.Equal(
            created.Id,
            available.Id);


        var eventTypes =
            await db.ArtifactTypeAuditEvents
                .OrderBy(
                    x => x.OccurredAtUtc)
                .Select(
                    x => x.EventType)
                .ToArrayAsync();


        Assert.Contains(
            "artifact_type.created",
            eventTypes);

        Assert.Contains(
            "artifact_type.deactivated",
            eventTypes);

        Assert.Contains(
            "artifact_type.activated",
            eventTypes);
    }


    [Fact]
    public async Task
        CrossTargetArtifactTypeIdentity_IsNotDiscoverable()
    {
        await using var db =
            CreateDb();

        var owningTarget =
            Guid.NewGuid();

        var otherTarget =
            Guid.NewGuid();

        var service =
            new ArtifactTypeTenantService(
                db);


        var created =
            await service.CreateAsync(
                new CreateArtifactTypeCommand(
                    owningTarget,
                    ArtifactTypeScopes.Organization,
                    "audit-log",
                    "Audit Log",
                    null,
                    DirectActor(
                        owningTarget)));


        await Assert.ThrowsAsync<
            ArtifactTypeNotFoundException>(
            () =>
                service.GetAsync(
                    otherTarget,
                    created.Id));


        var otherTargetTypes =
            await service.ListAsync(
                otherTarget,
                includeInactive: true);


        Assert.Empty(
            otherTargetTypes);
    }


    private static DefinitionActorContext
        DirectActor(
            Guid organizationId)
    {
        return
            new DefinitionActorContext(
                Guid.NewGuid(),
                organizationId,
                "DirectMember",
                null,
                null);
    }


    private static DefinitionActorContext
        ProviderActor(
            Guid providerId)
    {
        return
            new DefinitionActorContext(
                Guid.NewGuid(),
                providerId,
                "ProviderDelegated",
                "Consultant",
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


        return
            new TenantDbContext(
                options);
    }
}
