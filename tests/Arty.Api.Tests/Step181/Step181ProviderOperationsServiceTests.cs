using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services;
using Arty.Api.Services.Authority;
using Arty.Application.ProviderOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step181;

public sealed class Step181ProviderOperationsServiceTests
{
    [Fact]
    public async Task External_grant_cannot_register_replica()
    {
        await using var db =
            CreateDb();

        var organization =
            await SeedLegacyAsync(
                db);

        var context =
            Context(
                organization.Id,
                AccessPath.ExternalGrant);

        var service =
            Service(
                db,
                context);

        await Assert.ThrowsAsync<
            ProviderOperationsException>(
                () =>
                    service.RegisterReplicaAsync(
                        organization.Id,
                        ReplicaRequest()));
    }

    [Fact]
    public async Task Replica_registration_is_idempotent()
    {
        await using var db =
            CreateDb();

        var organization =
            await SeedLegacyAsync(
                db);

        var service =
            Service(
                db,
                Context(
                    organization.Id));

        var request =
            ReplicaRequest();

        var first =
            await service.RegisterReplicaAsync(
                organization.Id,
                request);

        var second =
            await service.RegisterReplicaAsync(
                organization.Id,
                request);

        Assert.Equal(
            first.Id,
            second.Id);
    }

    [Fact]
    public async Task Healthy_replica_can_be_validated_and_promoted()
    {
        await using var db =
            CreateDb();

        var organization =
            await SeedLegacyAsync(
                db);

        var service =
            Service(
                db,
                Context(
                    organization.Id));

        var initial =
            await service.GetAuthorityAsync(
                organization.Id);

        var replica =
            await service.RegisterReplicaAsync(
                organization.Id,
                ReplicaRequest());

        var hash =
            new string('a', 64);

        _ =
            await service.ReportReplicaCheckpointAsync(
                organization.Id,
                replica.Id,
                new ReportOrganizationReplicaCheckpointRequest(
                    Guid.NewGuid(),
                    initial.AuthorityEpoch,
                    10,
                    10,
                    hash,
                    hash));

        var beforeBegin =
            await service.GetAuthorityAsync(
                organization.Id);

        var transition =
            await service.BeginTransitionAsync(
                organization.Id,
                new BeginOrganizationAuthorityTransitionRequest(
                    Guid.NewGuid(),
                    replica.Id,
                    beforeBegin.AuthorityEpoch,
                    beforeBegin.ConcurrencyToken,
                    "Promote validated replica."));

        var afterBegin =
            await service.GetAuthorityAsync(
                organization.Id);

        Assert.Equal(
            OrganizationAuthorityStatuses.Transitioning,
            afterBegin.Status);

        _ =
            await service.ReportReplicaCheckpointAsync(
                organization.Id,
                replica.Id,
                new ReportOrganizationReplicaCheckpointRequest(
                    Guid.NewGuid(),
                    afterBegin.AuthorityEpoch,
                    11,
                    11,
                    hash,
                    hash));

        var currentTransition =
            Assert.Single(
                await service.ListTransitionsAsync(
                    organization.Id));

        var validated =
            await service.ValidateTransitionAsync(
                organization.Id,
                transition.Id,
                new OrganizationAuthorityTransitionCommandRequest(
                    Guid.NewGuid(),
                    afterBegin.ConcurrencyToken,
                    currentTransition.ConcurrencyToken));

        var afterValidate =
            await service.GetAuthorityAsync(
                organization.Id);

        var committed =
            await service.CommitTransitionAsync(
                organization.Id,
                transition.Id,
                new OrganizationAuthorityTransitionCommandRequest(
                    Guid.NewGuid(),
                    afterValidate.ConcurrencyToken,
                    validated.ConcurrencyToken));

        Assert.Equal(
            OrganizationAuthorityStatuses.Stable,
            committed.Status);

        Assert.Equal(
            replica.Id,
            committed.CurrentInstanceId);

        Assert.Equal(
            2,
            committed.AuthorityEpoch);

        Assert.Null(
            committed.PendingTransitionId);
    }

    [Fact]
    public async Task Divergence_during_transition_requires_reconciliation()
    {
        await using var db =
            CreateDb();

        var organization =
            await SeedLegacyAsync(
                db);

        var service =
            Service(
                db,
                Context(
                    organization.Id));

        var initial =
            await service.GetAuthorityAsync(
                organization.Id);

        var replica =
            await service.RegisterReplicaAsync(
                organization.Id,
                ReplicaRequest());

        var hash =
            new string('a', 64);

        _ =
            await service.ReportReplicaCheckpointAsync(
                organization.Id,
                replica.Id,
                new ReportOrganizationReplicaCheckpointRequest(
                    Guid.NewGuid(),
                    initial.AuthorityEpoch,
                    5,
                    5,
                    hash,
                    hash));

        var ready =
            await service.GetAuthorityAsync(
                organization.Id);

        _ =
            await service.BeginTransitionAsync(
                organization.Id,
                new BeginOrganizationAuthorityTransitionRequest(
                    Guid.NewGuid(),
                    replica.Id,
                    ready.AuthorityEpoch,
                    ready.ConcurrencyToken,
                    "Test divergent transition."));

        var transitioning =
            await service.GetAuthorityAsync(
                organization.Id);

        _ =
            await service.ReportReplicaCheckpointAsync(
                organization.Id,
                replica.Id,
                new ReportOrganizationReplicaCheckpointRequest(
                    Guid.NewGuid(),
                    transitioning.AuthorityEpoch,
                    6,
                    6,
                    new string('a', 64),
                    new string('b', 64)));

        var result =
            await service.GetAuthorityAsync(
                organization.Id);

        Assert.Equal(
            OrganizationAuthorityStatuses.ReconciliationRequired,
            result.Status);
    }

    [Fact]
    public async Task Reconciliation_can_explicitly_restore_source()
    {
        await using var db =
            CreateDb();

        var organization =
            await SeedLegacyAsync(
                db);

        var service =
            Service(
                db,
                Context(
                    organization.Id));

        var initial =
            await service.GetAuthorityAsync(
                organization.Id);

        var sourceId =
            initial.CurrentInstanceId;

        var replica =
            await service.RegisterReplicaAsync(
                organization.Id,
                ReplicaRequest());

        var hash =
            new string('a', 64);

        _ =
            await service.ReportReplicaCheckpointAsync(
                organization.Id,
                replica.Id,
                new ReportOrganizationReplicaCheckpointRequest(
                    Guid.NewGuid(),
                    initial.AuthorityEpoch,
                    5,
                    5,
                    hash,
                    hash));

        var ready =
            await service.GetAuthorityAsync(
                organization.Id);

        var transition =
            await service.BeginTransitionAsync(
                organization.Id,
                new BeginOrganizationAuthorityTransitionRequest(
                    Guid.NewGuid(),
                    replica.Id,
                    ready.AuthorityEpoch,
                    ready.ConcurrencyToken,
                    "Test source restoration."));

        var transitioning =
            await service.GetAuthorityAsync(
                organization.Id);

        _ =
            await service.ReportReplicaCheckpointAsync(
                organization.Id,
                replica.Id,
                new ReportOrganizationReplicaCheckpointRequest(
                    Guid.NewGuid(),
                    transitioning.AuthorityEpoch,
                    6,
                    7,
                    hash,
                    hash));

        var reconciliation =
            await service.GetAuthorityAsync(
                organization.Id);

        var transitionState =
            Assert.Single(
                await service.ListTransitionsAsync(
                    organization.Id));

        var restored =
            await service.ReconcileTransitionAsync(
                organization.Id,
                transition.Id,
                new ReconcileOrganizationAuthorityTransitionRequest(
                    Guid.NewGuid(),
                    reconciliation.ConcurrencyToken,
                    transitionState.ConcurrencyToken,
                    OrganizationAuthorityReconciliationActions.RestoreSource,
                    "Explicitly retain the original authority."));

        Assert.Equal(
            OrganizationAuthorityStatuses.Stable,
            restored.Status);

        Assert.Equal(
            sourceId,
            restored.CurrentInstanceId);

        Assert.Equal(
            1,
            restored.AuthorityEpoch);
    }

    private static ProviderOperationsAuthorityService
        Service(
            ArtyDbContext db,
            ActiveSecurityContext current)
    {
        var authorityResolver =
            new OrganizationDataAuthorityResolver(
                db);

        return new ProviderOperationsAuthorityService(
            db,
            new StaticSecurityContext(
                current),
            authorityResolver);
    }

    private static ActiveSecurityContext Context(
        Guid organizationId,
        AccessPath accessPath =
            AccessPath.DirectMember)
    {
        return new ActiveSecurityContext(
            Guid.NewGuid(),
            organizationId,
            accessPath ==
                AccessPath.DirectMember
                ? organizationId
                : null,
            null,
            accessPath,
            accessPath ==
                AccessPath.ExternalGrant
                ? AccessDesignation.Assessor
                : null,
            accessPath ==
                AccessPath.DirectMember
                ? null
                : Guid.NewGuid(),
            new HashSet<string>(
                new[]
                {
                    ArtyPermissions.ProviderOperations.View,
                    ArtyPermissions.ProviderOperations.Manage,
                    ArtyPermissions.Authority.Transfer,
                    ArtyPermissions.Replica.Manage,
                    ArtyPermissions.Replica.Reconcile
                },
                StringComparer.Ordinal));
    }

    private static RegisterOrganizationReplicaRequest
        ReplicaRequest()
    {
        return new RegisterOrganizationReplicaRequest(
            Guid.NewGuid(),
            OrganizationDataHostingModels.OrganizationManaged,
            "replica.example.test",
            "arty_replica_" +
                Guid.NewGuid().ToString("N"),
            "default",
            null,
            "secretref:env:ARTY_STEP181_TEST_DB");
    }

    private static async Task<Organization>
        SeedLegacyAsync(
            ArtyDbContext db)
    {
        var organization =
            new Organization
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Step 181 Organization",

                Slug =
                    "step181-" +
                    Guid.NewGuid().ToString("N"),

                IsActive =
                    true
            };

        var tenant =
            new TenantDatabase
            {
                Id =
                    Guid.NewGuid(),

                OrganizationId =
                    organization.Id,

                DatabaseName =
                    TenantDatabaseConventions
                        .GetDatabaseName(
                            organization.Id),

                ServerHost =
                    "localhost",

                ProvisioningStatus =
                    TenantProvisioningStatuses.Provisioned
            };

        db.AddRange(
            organization,
            tenant);

        await db.SaveChangesAsync();

        return organization;
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "step181-service-" +
                    Guid.NewGuid())
                .Options;

        return new ArtyDbContext(
            options);
    }

    private sealed class StaticSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public StaticSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}