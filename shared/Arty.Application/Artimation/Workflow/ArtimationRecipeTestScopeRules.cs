using System.Text.Json.Nodes;
namespace Arty.Application.Artimation.Workflow;

public static class ArtimationRecipeTestModes
{
    public const string Step = "Step";
    public const string Branch = "Branch";
    public const string From = "From";
    public const string Through = "Through";
    public const string Run = "Run";
    public static IReadOnlyList<string> All { get; } = [Step, Branch, From, Through, Run];
}

// Planning only: this proof is not a runner credential, execution result or evidence receipt.
public sealed record ArtimationRecipeTestScope(string Mode, string? NodeId, string SourcePlanFingerprint,
    string ScopedPlanFingerprint, IReadOnlyList<string> NodeIds, string Fingerprint);
public sealed record ArtimationScopedRecipeTestPlan(ArtimationRecipeTestScope Scope, ArtimationCompiledRecipe Compiled);

public static class ArtimationRecipeTestScopeRules
{
    public static ArtimationScopedRecipeTestPlan Build(ArtimationRecipeDraft draft, string mode, string? nodeId)
    {
        if (!ArtimationRecipeTestModes.All.Contains(mode, StringComparer.Ordinal) ||
            (mode == ArtimationRecipeTestModes.Run ? nodeId is not null : string.IsNullOrWhiteSpace(nodeId))) throw Invalid();
        var normalized = ArtimationGovernanceRules.NormalizeRecipeDraft(draft);
        if (normalized.SchemaVersion != ArtimationWorkflowSchemaVersions.Graph) throw Invalid();
        var source = ArtimationWorkflowCompiler.CompileForPublication(normalized.SchemaVersion, normalized.RecipeJson, normalized.RunnerType, normalized.ServiceType);
        if (mode == ArtimationRecipeTestModes.Run) return Seal(mode, null, source, source);
        var graph = JsonNode.Parse(source.NormalizedRecipeJson)!.AsObject();
        var nodes = graph["nodes"]!.AsArray().Select(value => value!.AsObject()).ToDictionary(value => value["id"]!.GetValue<string>(), StringComparer.Ordinal);
        if (!nodes.TryGetValue(nodeId!, out var selected)) throw Invalid();
        if (mode == ArtimationRecipeTestModes.Step && selected["type"]!.GetValue<string>() is not (ArtimationWorkflowNodeTypes.Action or ArtimationWorkflowNodeTypes.Validation)) throw Invalid();
        var selectedIds = new HashSet<string>(StringComparer.Ordinal);
        var entry = nodeId!;
        var compiledNodes = source.Plan.Nodes.ToDictionary(value => value.Id, StringComparer.Ordinal);
        void Include(string id)
        {
            if (!selectedIds.Add(id)) return;
            // Explicit next edges cross a requested test boundary. Structural control/fallback children remain intact.
            var next = nodes[id]["next"]?.AsArray().Select(value => value!.GetValue<string>()).ToHashSet(StringComparer.Ordinal) ?? [];
            foreach (var child in compiledNodes[id].Successors.Where(value => !next.Contains(value))) Include(child);
        }
        if (mode is ArtimationRecipeTestModes.From or ArtimationRecipeTestModes.Through)
        {
            entry = source.Plan.EntryNodeId;
            var root = nodes[entry];
            if (root["type"]!.GetValue<string>() != ArtimationWorkflowNodeTypes.Sequence) throw Invalid();
            var children = root["children"]!.AsArray().Select(value => value!.GetValue<string>()).ToArray();
            var index = Array.IndexOf(children, nodeId!);
            // Range tests require an explicit root sequence boundary; never infer execution through an enclosing condition/loop.
            if (index < 0) throw Invalid();
            var range = mode == ArtimationRecipeTestModes.From ? children.Skip(index) : children.Take(index + 1);
            var roots = range.ToArray(); root["children"] = new JsonArray(roots.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray());
            selectedIds.Add(entry); foreach (var child in roots) Include(child);
        }
        else Include(entry);
        if (selectedIds.Any(id => compiledNodes[id].Dependencies.Any(dependency => !selectedIds.Contains(dependency)))) throw Invalid();
        foreach (var id in selectedIds) nodes[id].Remove("next");
        graph["entryNodeId"] = entry;
        graph["nodes"] = new JsonArray(selectedIds.Order(StringComparer.Ordinal).Select(id => (JsonNode?)nodes[id].DeepClone()).ToArray());
        // Final production output bindings never widen a test's selected execution scope.
        graph["outputs"] = new JsonArray();
        if (graph["referenceImages"] is JsonArray images)
            graph["referenceImages"] = new JsonArray(images.Where(image => image is JsonObject && selectedIds.Contains(image["nodeId"]!.GetValue<string>())).Select(image => image!.DeepClone()).ToArray());
        var scoped = ArtimationWorkflowCompiler.CompileForPublication(normalized.SchemaVersion, graph.ToJsonString(), normalized.RunnerType, normalized.ServiceType);
        return Seal(mode, nodeId, source, scoped);
    }
    private static ArtimationScopedRecipeTestPlan Seal(string mode, string? nodeId, ArtimationCompiledRecipe source, ArtimationCompiledRecipe scoped)
    {
        var ids = scoped.Plan.Nodes.Select(value => value.Id).Order(StringComparer.Ordinal).ToArray();
        var fingerprint = ArtimationFingerprint.ComputeObject(new { mode, nodeId, sourcePlanFingerprint = source.Plan.Fingerprint, scopedPlanFingerprint = scoped.Plan.Fingerprint, nodeIds = ids });
        return new(new(mode, nodeId, source.Plan.Fingerprint, scoped.Plan.Fingerprint, ids, fingerprint), scoped);
    }
    private static ArtimationValidationException Invalid() => new("artimation.recipe.test_scope.invalid", "Choose a valid saved graph scope; range tests require a direct root sequence child and complete control dependencies.");
}
