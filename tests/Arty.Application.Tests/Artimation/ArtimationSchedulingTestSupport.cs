using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Tests.Artimation;

internal static class ArtimationSchedulingTestSupport
{
    internal static readonly DateTime Start = new(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);

    internal static ArtimationExecutablePlan Compiled(
        string[] nodes, string variables = "[]", string outputs = "[]", string runner = "Windows") =>
        ArtimationWorkflowCompiler.Compile(2,
            "{\"graphVersion\":2,\"entryNodeId\":\"root\",\"variables\":" + variables +
            ",\"outputs\":" + outputs + ",\"nodes\":[" + string.Join(",", nodes) + "]}",
            runner, runner == "Windows" ? "windows.local" : "browser.service").Plan;

    internal static ArtimationSchedulingModel Model(
        string[] nodes, string variables = "[]", string outputs = "[]",
        ArtimationSchedulingLimits? limits = null) =>
        ArtimationSchedulingModel.Create(Compiled(nodes, variables, outputs), limits);

    internal static string Action(string id, string? next = null) =>
        "{\"id\":\"" + id + "\",\"type\":\"action\",\"actionType\":\"windows.system-info\",\"actionVersion\":1" +
        (next is null ? "" : ",\"next\":[\"" + next + "\"]") + "}";

    internal static ArtimationScheduleDecision Decide(ArtimationSchedulingModel model,
        IReadOnlyList<ArtimationScheduleObservation>? facts = null, string variables = "{}", int now = 10) =>
        ArtimationWorkflowScheduler.PlanNext(model, variables, facts ?? Array.Empty<ArtimationScheduleObservation>(),
            Start, Start.AddSeconds(now));

    internal static ArtimationScheduleObservation Complete(
        ArtimationScheduledAction action, string outputs = "{\"result\":true}", bool succeeded = true, int at = 1)
    {
        var canonical = ArtimationInvocationRules.CanonicalObject(succeeded ? outputs : "{}", 65536);
        var code = succeeded ? null : "action.failed";
        return new ArtimationScheduleObservation(action.FramePath, action.NodeId, action.ActionType, action.ActionVersion,
            action.InputFingerprint, succeeded ? ArtimationInvocationStates.Succeeded : ArtimationInvocationStates.Failed,
            canonical, ArtimationInvocationRules.OutcomeFingerprint(succeeded, canonical, code, null),
            code, null, Start.AddSeconds(at - 1), Start.AddSeconds(at));
    }

    internal static ArtimationScheduleObservation Running(ArtimationScheduledAction action) =>
        new(action.FramePath, action.NodeId, action.ActionType, action.ActionVersion, action.InputFingerprint,
            ArtimationInvocationStates.Running, null, null, null, null, Start, null);

    internal static string NonemptyAccept =>
        "\"accept\":{\"validator\":\"output.nonempty\",\"validatorVersion\":1,\"source\":\"outputs.last.result\"}";
}
