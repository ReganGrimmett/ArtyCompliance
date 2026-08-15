using Arty.Api.Data.Tenant.Execution;

namespace Arty.Api.Tests;

public sealed class AssessmentExecutionTenantModelTests
{
    [Fact]
    public void NodeState_HasIndependentConcurrencyToken()
    {
        var state =
            new AssessmentExecutionNodeState();

        Assert.NotEqual(
            Guid.Empty,
            state.Id);

        Assert.NotEqual(
            Guid.Empty,
            state.ConcurrencyToken);
    }

    [Fact]
    public void NodeState_PreservesExecutionNarrativeFields()
    {
        var state =
            new AssessmentExecutionNodeState
            {
                ImplementationStatement =
                    "Implementation",
                AssessmentNotes =
                    "Notes",
                DeterminationRationale =
                    "Rationale"
            };

        Assert.Equal(
            "Implementation",
            state.ImplementationStatement);

        Assert.Equal(
            "Notes",
            state.AssessmentNotes);

        Assert.Equal(
            "Rationale",
            state.DeterminationRationale);
    }

    [Fact]
    public void History_PreservesActorAndTargetContext()
    {
        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var user =
            Guid.NewGuid();

        var grant =
            Guid.NewGuid();

        var history =
            new AssessmentExecutionNodeHistory
            {
                ActorUserId = user,
                ActorOrganizationId = actor,
                TargetOrganizationId = target,
                AccessPath = "ExternalGrant",
                Designation = "Assessor",
                AccessGrantId = grant
            };

        Assert.Equal(user, history.ActorUserId);
        Assert.Equal(actor, history.ActorOrganizationId);
        Assert.Equal(target, history.TargetOrganizationId);
        Assert.Equal(grant, history.AccessGrantId);
    }
}