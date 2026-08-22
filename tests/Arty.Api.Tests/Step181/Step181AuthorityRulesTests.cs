using Arty.Application.ProviderOperations;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Step181;

public sealed class Step181AuthorityRulesTests
{
    [Fact]
    public void Equal_sequence_and_hash_is_healthy()
    {
        var hash =
            new string('a', 64);

        Assert.Equal(
            OrganizationReplicaStatuses.Healthy,
            Step181ProviderOperationsRules.ClassifyReplica(
                10,
                10,
                hash,
                hash));
    }

    [Fact]
    public void Behind_replica_is_lagging()
    {
        Assert.Equal(
            OrganizationReplicaStatuses.Lagging,
            Step181ProviderOperationsRules.ClassifyReplica(
                10,
                9,
                new string('a', 64),
                new string('b', 64)));
    }

    [Fact]
    public void Ahead_replica_is_diverged()
    {
        Assert.Equal(
            OrganizationReplicaStatuses.Diverged,
            Step181ProviderOperationsRules.ClassifyReplica(
                10,
                11,
                new string('a', 64),
                new string('a', 64)));
    }

    [Fact]
    public void Equal_sequence_different_hash_is_diverged()
    {
        Assert.Equal(
            OrganizationReplicaStatuses.Diverged,
            Step181ProviderOperationsRules.ClassifyReplica(
                10,
                10,
                new string('a', 64),
                new string('b', 64)));
    }

    [Fact]
    public void Physical_database_name_rejects_connection_syntax()
    {
        Assert.Throws<ArgumentException>(
            () =>
                Step181ProviderOperationsRules
                    .RequireDatabaseName(
                        "db;Password=secret"));
    }

    [Fact]
    public void Hosted_registration_value_is_recognized()
    {
        Assert.Equal(
            OrganizationDataHostingModels.Hosted,
            Step181ProviderOperationsRules.NormalizeHostingModel(
                "hosted"));
    }

    [Fact]
    public void External_grants_never_receive_step181_permissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                ArtyPermissions.All);

        Assert.DoesNotContain(
            ArtyPermissions.ProviderOperations.View,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.ProviderOperations.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Authority.Transfer,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Replica.Manage,
            effective);

        Assert.DoesNotContain(
            ArtyPermissions.Replica.Reconcile,
            effective);
    }
}