namespace Arty.Application.Artimation.Workflow;

public static class ArtimationWorkflowSchemaVersions
{
    public const int LegacySequential = 1;

    public const int Graph = 2;

    public const int Current = Graph;
}

public static class ArtimationExecutablePlanVersions
{
    public const int Current = 1;
}

public static class ArtimationWorkflowCompatibilityModes
{
    public const string LegacyOpaqueRecipe =
        "LegacyOpaqueRecipe";

    public const string TypedGraph =
        "TypedGraph";
}

public sealed record ArtimationWorkflowVariable(
    string Name,
    string Type,
    bool IsRequired,
    string? DefaultValueJson);

public sealed record ArtimationWorkflowOutput(
    string Name,
    string Type,
    string Source);

public sealed record ArtimationExecutableNode(
    string Id,
    string Type,
    string FailureBehavior,
    string ConfigurationJson,
    IReadOnlyList<string> Successors,
    IReadOnlyList<string> Dependencies);

public sealed record ArtimationExecutablePlan(
    int PlanSchemaVersion,
    int SourceRecipeSchemaVersion,
    int GraphSchemaVersion,
    string RunnerType,
    string ServiceType,
    string EntryNodeId,
    IReadOnlyList<ArtimationWorkflowVariable> Variables,
    IReadOnlyList<ArtimationWorkflowOutput> Outputs,
    IReadOnlyList<ArtimationExecutableNode> Nodes,
    string CompatibilityMode,
    string Fingerprint);

public sealed record ArtimationCompiledRecipe(
    string NormalizedRecipeJson,
    ArtimationExecutablePlan Plan);