using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step181;

public sealed class Step181AuthorityPersistenceTests
{
    [Fact]
    public void Authority_model_has_one_state_per_organization()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    OrganizationAuthorityState));

        Assert.NotNull(entity);

        Assert.Equal(
            nameof(
                OrganizationAuthorityState
                    .OrganizationId),
            Assert.Single(
                entity!.FindPrimaryKey()!
                    .Properties)
                .Name);
    }

    [Fact]
    public void Data_instance_has_no_independent_authority_flag()
    {
        Assert.DoesNotContain(
            typeof(OrganizationDataInstance)
                .GetProperties(),
            property =>
                string.Equals(
                    property.Name,
                    "IsAuthoritative",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Authority_concurrency_tokens_are_configured()
    {
        using var db =
            CreateDb();

        foreach (
            var type
            in new[]
            {
                typeof(OrganizationDataInstance),
                typeof(OrganizationAuthorityState),
                typeof(OrganizationAuthorityTransition)
            })
        {
            var entity =
                db.Model.FindEntityType(type)!;

            var token =
                entity.FindProperty(
                    "ConcurrencyToken");

            Assert.NotNull(token);
            Assert.True(token!.IsConcurrencyToken);
        }
    }

    [Fact]
    public async Task Transition_event_history_is_immutable()
    {
        await using var db =
            CreateDb();

        var value =
            new OrganizationAuthorityTransitionEvent
            {
                TransitionId =
                    Guid.NewGuid(),

                OrganizationId =
                    Guid.NewGuid(),

                EventType =
                    "Requested",

                AuthorityEpoch =
                    2,

                FromInstanceId =
                    Guid.NewGuid(),

                ToInstanceId =
                    Guid.NewGuid(),

                ActorUserId =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    Guid.NewGuid(),

                AccessPath =
                    "DirectMember"
            };

        db.OrganizationAuthorityTransitionEvents.Add(
            value);

        await db.SaveChangesAsync();

        value.EventType =
            "Changed";

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    [Fact]
    public async Task Replica_checkpoint_history_is_immutable()
    {
        await using var db =
            CreateDb();

        var value =
            new OrganizationReplicaCheckpoint
            {
                OrganizationId =
                    Guid.NewGuid(),

                IdempotencyKey =
                    Guid.NewGuid(),

                SourceAuthorityInstanceId =
                    Guid.NewGuid(),

                ReplicaInstanceId =
                    Guid.NewGuid(),

                AuthorityEpoch =
                    1,

                SourceFingerprint =
                    new string('a', 64),

                ReplicaFingerprint =
                    new string('a', 64),

                Status =
                    "Healthy",

                ReportedByUserId =
                    Guid.NewGuid(),

                AccessPath =
                    "DirectMember"
            };

        db.OrganizationReplicaCheckpoints.Add(
            value);

        await db.SaveChangesAsync();

        db.OrganizationReplicaCheckpoints.Remove(
            value);

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "step181-persistence-" +
                    Guid.NewGuid())
                .Options;

        return new ArtyDbContext(
            options);
    }
}