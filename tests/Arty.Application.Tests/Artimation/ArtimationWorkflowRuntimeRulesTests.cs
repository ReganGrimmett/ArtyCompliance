using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationWorkflowRuntimeRulesTests
{
    [Fact]
    public void Ready_node_can_start()
    {
        Assert.True(
            ArtimationWorkflowRuntimeRules.CanTransition(
                ArtimationWorkflowNodeStates.Ready,
                ArtimationWorkflowNodeStates.Running));
    }

    [Fact]
    public void Running_node_can_wait_for_retry()
    {
        Assert.True(
            ArtimationWorkflowRuntimeRules.CanTransition(
                ArtimationWorkflowNodeStates.Running,
                ArtimationWorkflowNodeStates.WaitingRetry));
    }

    [Fact]
    public void Cancelled_node_is_terminal()
    {
        Assert.False(
            ArtimationWorkflowRuntimeRules.CanTransition(
                ArtimationWorkflowNodeStates.Cancelled,
                ArtimationWorkflowNodeStates.Ready));
    }

    [Fact]
    public void Invalid_transition_is_rejected()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        ArtimationWorkflowRuntimeRules
                            .ValidateTransition(
                                ArtimationWorkflowNodeStates.Pending,
                                ArtimationWorkflowNodeStates.Succeeded));

        Assert.Equal(
            "artimation.workflow.node.transition.invalid",
            exception.Code);
    }

    [Fact]
    public void Checkpoint_json_is_canonicalized()
    {
        var result =
            ArtimationWorkflowRuntimeRules
                .NormalizeCheckpointJson(
                    """{"b":2,"a":1}""");

        Assert.Equal(
            """{"a":1,"b":2}""",
            result);
    }

    [Fact]
    public void Checkpoint_must_be_an_object()
    {
        var exception =
            Assert.Throws<
                ArtimationValidationException>(
                    () =>
                        ArtimationWorkflowRuntimeRules
                            .NormalizeCheckpointJson(
                                """["invalid"]"""));

        Assert.Equal(
            "artimation.workflow.node.checkpoint.invalid",
            exception.Code);
    }
}