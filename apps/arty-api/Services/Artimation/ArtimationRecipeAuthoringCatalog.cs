using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
namespace Arty.Api.Services.Artimation;

public sealed record ArtimationAuthoringPort(string Name, string Kind);
public sealed record ArtimationAuthoringNode(string Type, IReadOnlyList<ArtimationAuthoringPort> Ports, IReadOnlyList<ArtimationWorkflowActionInputDescriptor> Inputs);
public sealed record ArtimationRecipeAuthoringCapabilities(int SchemaVersion, int MaximumNodes,
    IReadOnlyList<string> RunnerTypes, IReadOnlyList<string> ValueTypes, IReadOnlyList<string> FailureBehaviors,
    IReadOnlyList<ArtimationAuthoringNode> Nodes, IReadOnlyList<ArtimationWorkflowActionDescriptor> Actions,
    IReadOnlyList<ArtimationWorkflowActionDescriptor> RecordingActions, int MaximumRecordingActions, int MaximumReferenceImageBytes);
public static class ArtimationRecipeAuthoringCatalog
{
    public static ArtimationRecipeAuthoringCapabilities Read(ActiveSecurityContext? current, Guid owner)
    {
        ArtimationRecipeWorkspaceAuthority.RequireOwner(current, owner, ArtyPermissions.Artimation.Automation.View);
        return new(ArtimationWorkflowSchemaVersions.Current, ArtimationWorkflowLimits.MaxNodes,
            ArtimationRunnerTypes.All.Order().ToArray(), ArtimationWorkflowValueTypes.All.Order().ToArray(),
            ArtimationWorkflowFailureBehaviors.All.Order().ToArray(),
            ArtimationWorkflowNodeTypes.Authored.Order().Select(type => new ArtimationAuthoringNode(type, Ports(type), Inputs(type))).ToArray(),
            ArtimationWorkflowActionCatalog.All, ArtimationRecordingRules.ActionDescriptors, ArtimationRecordingRules.MaximumActions, ArtimationReferenceImageRules.MaximumBytes);
    }
    private static ArtimationWorkflowActionInputDescriptor[] Inputs(string type) => type switch
    {
        ArtimationWorkflowNodeTypes.Condition or ArtimationWorkflowNodeTypes.Switch => [new("expression","string",true,4000)],
        ArtimationWorkflowNodeTypes.Validation => [new("validator","string",true,128)],
        ArtimationWorkflowNodeTypes.Retry => [new("maxAttempts","integer",true,MinimumInteger:1,MaximumInteger:ArtimationWorkflowLimits.MaxRetryAttempts),
            new("baseDelaySeconds","integer",true,MinimumInteger:0,MaximumInteger:ArtimationWorkflowLimits.MaxRetryBaseDelaySeconds)],
        ArtimationWorkflowNodeTypes.ForEach => [new("source","string",true,4000),new("itemVariable","string",true,128),
            new("maxItems","integer",true,MinimumInteger:1,MaximumInteger:ArtimationWorkflowLimits.MaxForEachItems)],
        ArtimationWorkflowNodeTypes.RepeatUntil => [new("condition","string",true,4000),
            new("maxIterations","integer",true,MinimumInteger:1,MaximumInteger:ArtimationWorkflowLimits.MaxRepeatIterations)],
        ArtimationWorkflowNodeTypes.Parallel => [new("maxDegreeOfParallelism","integer",true,MinimumInteger:1,MaximumInteger:ArtimationWorkflowLimits.MaxDegreeOfParallelism)],
        ArtimationWorkflowNodeTypes.Join => [new("mode","string",true,16)],
        _ => []
    };
    private static ArtimationAuthoringPort[] Ports(string type) => type switch
    {
        ArtimationWorkflowNodeTypes.Sequence => [new("children", "list")],
        ArtimationWorkflowNodeTypes.Condition => [new("trueNode", "single"), new("falseNode", "single")],
        ArtimationWorkflowNodeTypes.Switch => [new("cases", "map"), new("defaultNode", "single")],
        ArtimationWorkflowNodeTypes.Retry => [new("targetNode", "single")],
        ArtimationWorkflowNodeTypes.AttemptGroup => [new("attempts", "list")],
        ArtimationWorkflowNodeTypes.Fallback => [new("primaryNode", "single"), new("fallbackNodes", "list")],
        ArtimationWorkflowNodeTypes.ForEach or ArtimationWorkflowNodeTypes.RepeatUntil => [new("bodyNode", "single")],
        ArtimationWorkflowNodeTypes.Parallel => [new("branches", "list"), new("joinNode", "single")],
        ArtimationWorkflowNodeTypes.Join => [new("sourceNodes", "list")],
        _ => []
    };
}
