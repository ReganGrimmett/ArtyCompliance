using System.Text;
using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

public static class ArtimationWorkflowNodeStates
{
    public const string Pending = "Pending";
    public const string Ready = "Ready";
    public const string Running = "Running";
    public const string WaitingRetry = "WaitingRetry";
    public const string WaitingJoin = "WaitingJoin";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Skipped = "Skipped";
    public const string Cancelled = "Cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Pending,
                Ready,
                Running,
                WaitingRetry,
                WaitingJoin,
                Succeeded,
                Failed,
                Skipped,
                Cancelled
            },
            StringComparer.Ordinal);
}

public static class ArtimationWorkflowRuntimeRules
{
    public const int MaxCheckpointBytes =
        65536;

    public static bool CanTransition(
        string fromState,
        string toState)
    {
        if (
            !ArtimationWorkflowNodeStates.All.Contains(
                fromState) ||
            !ArtimationWorkflowNodeStates.All.Contains(
                toState))
        {
            return false;
        }

        return fromState switch
        {
            ArtimationWorkflowNodeStates.Pending =>
                toState is
                    ArtimationWorkflowNodeStates.Ready or
                    ArtimationWorkflowNodeStates.Skipped or
                    ArtimationWorkflowNodeStates.Cancelled,

            ArtimationWorkflowNodeStates.Ready =>
                toState is
                    ArtimationWorkflowNodeStates.Running or
                    ArtimationWorkflowNodeStates.Skipped or
                    ArtimationWorkflowNodeStates.Cancelled,

            ArtimationWorkflowNodeStates.Running =>
                toState is
                    ArtimationWorkflowNodeStates.Succeeded or
                    ArtimationWorkflowNodeStates.Failed or
                    ArtimationWorkflowNodeStates.WaitingRetry or
                    ArtimationWorkflowNodeStates.WaitingJoin or
                    ArtimationWorkflowNodeStates.Cancelled,

            ArtimationWorkflowNodeStates.WaitingRetry =>
                toState is
                    ArtimationWorkflowNodeStates.Ready or
                    ArtimationWorkflowNodeStates.Failed or
                    ArtimationWorkflowNodeStates.Cancelled,

            ArtimationWorkflowNodeStates.WaitingJoin =>
                toState is
                    ArtimationWorkflowNodeStates.Ready or
                    ArtimationWorkflowNodeStates.Failed or
                    ArtimationWorkflowNodeStates.Cancelled,

            /*
             * Re-entry is allowed only at this generic state-machine
             * layer. The tenant runtime service additionally requires
             * bounded retry/iteration authorization from the compiled
             * graph before permitting these transitions.
             */
            ArtimationWorkflowNodeStates.Succeeded =>
                toState ==
                    ArtimationWorkflowNodeStates.Ready,

            ArtimationWorkflowNodeStates.Failed =>
                toState ==
                    ArtimationWorkflowNodeStates.Ready,

            ArtimationWorkflowNodeStates.Skipped =>
                toState ==
                    ArtimationWorkflowNodeStates.Ready,

            ArtimationWorkflowNodeStates.Cancelled =>
                false,

            _ =>
                false
        };
    }

    public static void ValidateTransition(
        string fromState,
        string toState)
    {
        if (!CanTransition(fromState, toState))
        {
            throw new ArtimationValidationException(
                "artimation.workflow.node.transition.invalid",
                $"Workflow node cannot transition from '{fromState}' to '{toState}'.");
        }
    }

    public static string NormalizeCheckpointJson(
        string? checkpointJson)
    {
        var source =
            string.IsNullOrWhiteSpace(
                checkpointJson)
                ? "{}"
                : checkpointJson;

        string canonical;

        try
        {
            canonical =
                ArtimationFingerprint.CanonicalizeJson(
                    source);
        }
        catch (
            Exception exception)
            when (
                exception is JsonException ||
                exception is ArgumentException)
        {
            throw new ArtimationValidationException(
                "artimation.workflow.node.checkpoint.invalid",
                "Workflow node checkpoint must contain valid JSON.");
        }

        using var document =
            JsonDocument.Parse(
                canonical);

        if (
            document.RootElement.ValueKind !=
                JsonValueKind.Object)
        {
            throw new ArtimationValidationException(
                "artimation.workflow.node.checkpoint.invalid",
                "Workflow node checkpoint must be a JSON object.");
        }

        if (
            Encoding.UTF8.GetByteCount(
                canonical) >
            MaxCheckpointBytes)
        {
            throw new ArtimationValidationException(
                "artimation.workflow.node.checkpoint.limit",
                $"Workflow node checkpoint cannot exceed {MaxCheckpointBytes} UTF-8 bytes.");
        }

        return canonical;
    }
}