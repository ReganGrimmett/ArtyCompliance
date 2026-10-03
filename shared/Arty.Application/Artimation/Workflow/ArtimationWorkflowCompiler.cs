using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Artimation.Workflow;

public static class ArtimationWorkflowCompiler
{
    private static readonly Regex IdentifierPattern =
        new(
            "^[A-Za-z][A-Za-z0-9._-]{0,127}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly Regex SecretPropertyPattern =
        new(
            "(password|passwd|secret|clientsecret|client_secret|token|authorization|credential)",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant |
            RegexOptions.IgnoreCase);

        public static ArtimationCompiledRecipe CompileForPublication(
        int recipeSchemaVersion,
        string recipeJson,
        string runnerType,
        string serviceType)
    {
        /*
         * Compile first so established structural/schema rejection
         * codes remain authoritative. Semantic catalog validation
         * is the publication-only stage layered on top.
         */
        var compiled =
            Compile(
                recipeSchemaVersion,
                recipeJson,
                runnerType,
                serviceType);

        ArtimationWorkflowSemanticValidator
            .ValidateAuthoredRecipe(
                recipeSchemaVersion,
                compiled.NormalizedRecipeJson,
                runnerType,
                serviceType);

        if (
            recipeSchemaVersion ==
                ArtimationWorkflowSchemaVersions.Graph)
        {
            _ =
                ArtimationSchedulingModel.Create(
                    compiled.Plan,
                    requireRuntimeAdapters:
                        false);
        }

        return compiled;
    }

public static ArtimationCompiledRecipe Compile(
        int recipeSchemaVersion,
        string recipeJson,
        string runnerType,
        string serviceType)
    {
        if (string.IsNullOrWhiteSpace(recipeJson))
        {
            throw Validation(
                "artimation.workflow.json.required",
                "Workflow JSON is required.");
        }

        if (string.IsNullOrWhiteSpace(runnerType))
        {
            throw Validation(
                "artimation.workflow.runner.required",
                "Runner type is required.");
        }

        if (string.IsNullOrWhiteSpace(serviceType))
        {
            throw Validation(
                "artimation.workflow.service.required",
                "Service type is required.");
        }

        string normalizedRecipeJson;

        try
        {
            normalizedRecipeJson =
                ArtimationFingerprint.CanonicalizeJson(
                    recipeJson);
        }
        catch (
            Exception exception)
            when (
                exception is JsonException ||
                exception is ArgumentException)
        {
            throw Validation(
                "artimation.workflow.json.invalid",
                "Workflow JSON must contain valid JSON.");
        }

        if (
            recipeSchemaVersion ==
                ArtimationWorkflowSchemaVersions.LegacySequential)
        {
            return CompileLegacy(
                normalizedRecipeJson,
                runnerType.Trim(),
                serviceType.Trim());
        }

        if (
            recipeSchemaVersion !=
                ArtimationWorkflowSchemaVersions.Graph)
        {
            throw Validation(
                "artimation.workflow.schema.unsupported",
                $"Workflow schema version {recipeSchemaVersion} is not supported.");
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    normalizedRecipeJson);

            var root =
                document.RootElement;

            if (
                root.ValueKind !=
                    JsonValueKind.Object)
            {
                throw Validation(
                    "artimation.workflow.root.invalid",
                    "Workflow graph must be a JSON object.");
            }

            RejectSecretProperties(
                root);

            var graphVersion =
                RequireInt(
                    root,
                    "graphVersion",
                    1,
                    int.MaxValue);

            if (
                graphVersion !=
                    ArtimationWorkflowSchemaVersions.Graph)
            {
                throw Validation(
                    "artimation.workflow.graph_version.unsupported",
                    $"Graph version {graphVersion} is not supported.");
            }

            var entryNodeId =
                RequireIdentifier(
                    root,
                    "entryNodeId");

            var variables =
                ParseVariables(
                    root);

            var outputs =
                ParseOutputs(
                    root);

            var nodes =
                ParseNodes(
                    root);

            ValidateGraph(
                entryNodeId,
                nodes);

            var plan =
                new ArtimationExecutablePlan(
                    PlanSchemaVersion:
                        ArtimationExecutablePlanVersions.Current,
                    SourceRecipeSchemaVersion:
                        recipeSchemaVersion,
                    GraphSchemaVersion:
                        graphVersion,
                    RunnerType:
                        runnerType.Trim(),
                    ServiceType:
                        serviceType.Trim(),
                    EntryNodeId:
                        entryNodeId,
                    Variables:
                        variables,
                    Outputs:
                        outputs,
                    Nodes:
                        nodes,
                    CompatibilityMode:
                        ArtimationWorkflowCompatibilityModes.TypedGraph,
                    Fingerprint:
                        string.Empty);

            plan =
                plan with
                {
                    Fingerprint =
                        ComputePlanFingerprint(
                            plan)
                };

            return new ArtimationCompiledRecipe(
                NormalizedRecipeJson:
                    normalizedRecipeJson,
                Plan:
                    plan);
        }
        catch (ArtimationValidationException)
        {
            throw;
        }
        catch (JsonException)
        {
            throw Validation(
                "artimation.workflow.json.invalid",
                "Workflow graph contains invalid JSON.");
        }
        catch (InvalidOperationException)
        {
            throw Validation(
                "artimation.workflow.shape.invalid",
                "Workflow graph contains an invalid value shape.");
        }
        catch (FormatException)
        {
            throw Validation(
                "artimation.workflow.shape.invalid",
                "Workflow graph contains an invalid value.");
        }
    }

    public static ArtimationExecutablePlan ValidateCompiledPlan(
        string executablePlanJson,
        string expectedFingerprint,
        string expectedRunnerType,
        string expectedServiceType)
    {
        if (string.IsNullOrWhiteSpace(executablePlanJson))
        {
            throw Validation(
                "artimation.workflow.plan.required",
                "Compiled executable plan JSON is required.");
        }

        if (
            !ArtimationGovernanceRules.IsSha256(
                expectedFingerprint))
        {
            throw Validation(
                "artimation.workflow.plan.fingerprint.invalid",
                "Compiled executable plan fingerprint is invalid.");
        }

        string canonicalJson;

        try
        {
            canonicalJson =
                ArtimationFingerprint.CanonicalizeJson(
                    executablePlanJson);
        }
        catch (
            Exception exception)
            when (
                exception is JsonException ||
                exception is ArgumentException)
        {
            throw Validation(
                "artimation.workflow.plan.json.invalid",
                "Compiled executable plan JSON is invalid.");
        }

        ArtimationExecutablePlan? plan;

        try
        {
            plan =
                JsonSerializer.Deserialize<
                    ArtimationExecutablePlan>(
                        canonicalJson,
                        new JsonSerializerOptions(
                            JsonSerializerDefaults.Web));
        }
        catch (JsonException)
        {
            throw Validation(
                "artimation.workflow.plan.shape.invalid",
                "Compiled executable plan shape is invalid.");
        }

        if (plan is null)
        {
            throw Validation(
                "artimation.workflow.plan.shape.invalid",
                "Compiled executable plan is required.");
        }

        if (
            plan.PlanSchemaVersion !=
                ArtimationExecutablePlanVersions.Current)
        {
            throw Validation(
                "artimation.workflow.plan.schema.unsupported",
                $"Executable plan schema version {plan.PlanSchemaVersion} is not supported.");
        }

        if (
            plan.Nodes is null ||
            plan.Nodes.Count == 0)
        {
            throw Validation(
                "artimation.workflow.plan.nodes.required",
                "Executable plan must contain nodes.");
        }

        if (
            plan.Variables is null ||
            plan.Outputs is null)
        {
            throw Validation(
                "artimation.workflow.plan.collections.invalid",
                "Executable plan variables and outputs are required.");
        }

        if (
            !string.Equals(
                plan.RunnerType,
                expectedRunnerType,
                StringComparison.Ordinal) ||
            !string.Equals(
                plan.ServiceType,
                expectedServiceType,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artimation.workflow.plan.runtime_mismatch",
                "Compiled executable plan runtime metadata does not match the published recipe.");
        }

        if (
            !string.Equals(
                plan.CompatibilityMode,
                ArtimationWorkflowCompatibilityModes.TypedGraph,
                StringComparison.Ordinal) &&
            !string.Equals(
                plan.CompatibilityMode,
                ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artimation.workflow.plan.compatibility.invalid",
                "Compiled executable plan compatibility mode is invalid.");
        }

        if (
            string.Equals(
                plan.CompatibilityMode,
                ArtimationWorkflowCompatibilityModes.TypedGraph,
                StringComparison.Ordinal) &&
            plan.SourceRecipeSchemaVersion !=
                ArtimationWorkflowSchemaVersions.Graph)
        {
            throw Validation(
                "artimation.workflow.plan.source_schema.invalid",
                "Typed executable plan must originate from the graph recipe schema.");
        }

        if (
            string.Equals(
                plan.CompatibilityMode,
                ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe,
                StringComparison.Ordinal) &&
            plan.SourceRecipeSchemaVersion !=
                ArtimationWorkflowSchemaVersions.LegacySequential)
        {
            throw Validation(
                "artimation.workflow.plan.source_schema.invalid",
                "Legacy executable plan must originate from the legacy recipe schema.");
        }

        var nodeIds =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var node in plan.Nodes)
        {
            ValidateIdentifier(
                node.Id,
                "compiled node identifier");

            if (!nodeIds.Add(node.Id))
            {
                throw Validation(
                    "artimation.workflow.plan.node.duplicate",
                    $"Compiled executable plan contains duplicate node '{node.Id}'.");
            }

            if (
                !ArtimationWorkflowNodeTypes.Executable.Contains(
                    node.Type))
            {
                throw Validation(
                    "artimation.workflow.plan.node.type.invalid",
                    $"Compiled executable plan node '{node.Id}' has unsupported type '{node.Type}'.");
            }

            if (
                !ArtimationWorkflowFailureBehaviors.All.Contains(
                    node.FailureBehavior))
            {
                throw Validation(
                    "artimation.workflow.plan.failure_behavior.invalid",
                    $"Compiled executable plan node '{node.Id}' has an invalid failure behavior.");
            }

            if (
                node.Successors is null ||
                node.Dependencies is null ||
                string.IsNullOrWhiteSpace(
                    node.ConfigurationJson))
            {
                throw Validation(
                    "artimation.workflow.plan.node.shape.invalid",
                    $"Compiled executable plan node '{node.Id}' is incomplete.");
            }
        }

        ValidateGraph(
            plan.EntryNodeId,
            plan.Nodes);

        if (
            !ArtimationGovernanceRules.IsSha256(
                plan.Fingerprint))
        {
            throw Validation(
                "artimation.workflow.plan.fingerprint.invalid",
                "Compiled executable plan contains an invalid fingerprint.");
        }

        var computed =
            ComputePlanFingerprint(
                plan);

        if (
            !string.Equals(
                plan.Fingerprint,
                computed,
                StringComparison.Ordinal) ||
            !string.Equals(
                expectedFingerprint,
                computed,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artimation.workflow.plan.fingerprint.mismatch",
                "Compiled executable plan fingerprint verification failed.");
        }

        return plan;
    }
    private static ArtimationCompiledRecipe CompileLegacy(
        string normalizedRecipeJson,
        string runnerType,
        string serviceType)
    {
        using var document =
            JsonDocument.Parse(
                normalizedRecipeJson);

        const string legacyNodeId =
            "legacy-root";

        var nodes =
            new[]
            {
                new ArtimationExecutableNode(
                    Id:
                        legacyNodeId,
                    Type:
                        ArtimationWorkflowNodeTypes.Legacy,
                    FailureBehavior:
                        ArtimationWorkflowFailureBehaviors.Stop,
                    ConfigurationJson:
                        normalizedRecipeJson,
                    Successors:
                        Array.Empty<string>(),
                    Dependencies:
                        Array.Empty<string>())
            };

        var plan =
            new ArtimationExecutablePlan(
                PlanSchemaVersion:
                    ArtimationExecutablePlanVersions.Current,
                SourceRecipeSchemaVersion:
                    ArtimationWorkflowSchemaVersions.LegacySequential,
                GraphSchemaVersion:
                    ArtimationWorkflowSchemaVersions.LegacySequential,
                RunnerType:
                    runnerType,
                ServiceType:
                    serviceType,
                EntryNodeId:
                    legacyNodeId,
                Variables:
                    Array.Empty<ArtimationWorkflowVariable>(),
                Outputs:
                    Array.Empty<ArtimationWorkflowOutput>(),
                Nodes:
                    nodes,
                CompatibilityMode:
                    ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe,
                Fingerprint:
                    string.Empty);

        plan =
            plan with
            {
                Fingerprint =
                    ComputePlanFingerprint(
                        plan)
            };

        return new ArtimationCompiledRecipe(
            NormalizedRecipeJson:
                normalizedRecipeJson,
            Plan:
                plan);
    }

    private static IReadOnlyList<ArtimationWorkflowVariable>
        ParseVariables(
            JsonElement root)
    {
        if (
            !root.TryGetProperty(
                "variables",
                out var variablesElement))
        {
            return Array.Empty<ArtimationWorkflowVariable>();
        }

        if (
            variablesElement.ValueKind !=
                JsonValueKind.Array)
        {
            throw Validation(
                "artimation.workflow.variables.invalid",
                "Workflow variables must be an array.");
        }

        var variables =
            new List<ArtimationWorkflowVariable>();

        var names =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (
            var item in
            variablesElement.EnumerateArray())
        {
            if (
                variables.Count >=
                    ArtimationWorkflowLimits.MaxVariables)
            {
                throw Validation(
                    "artimation.workflow.variables.limit",
                    $"Workflow cannot contain more than {ArtimationWorkflowLimits.MaxVariables} variables.");
            }

            if (
                item.ValueKind !=
                    JsonValueKind.Object)
            {
                throw Validation(
                    "artimation.workflow.variable.invalid",
                    "Workflow variable must be an object.");
            }

            var name =
                RequireIdentifier(
                    item,
                    "name");

            if (!names.Add(name))
            {
                throw Validation(
                    "artimation.workflow.variable.duplicate",
                    $"Workflow variable '{name}' is duplicated.");
            }

            var type =
                RequireString(
                    item,
                    "type",
                    64);

            if (
                !ArtimationWorkflowValueTypes.All.Contains(
                    type))
            {
                throw Validation(
                    "artimation.workflow.variable.type.invalid",
                    $"Workflow variable '{name}' has unsupported type '{type}'.");
            }

            var isRequired =
                OptionalBoolean(
                    item,
                    "required",
                    false);

            string? defaultValueJson =
                null;

            if (
                item.TryGetProperty(
                    "default",
                    out var defaultValue))
            {
                defaultValueJson =
                    ArtimationFingerprint.CanonicalizeJson(
                        defaultValue.GetRawText());
            }

            variables.Add(
                new ArtimationWorkflowVariable(
                    Name:
                        name,
                    Type:
                        type,
                    IsRequired:
                        isRequired,
                    DefaultValueJson:
                        defaultValueJson));
        }

        return variables
            .OrderBy(
                value => value.Name,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static IReadOnlyList<ArtimationWorkflowOutput>
        ParseOutputs(
            JsonElement root)
    {
        if (
            !root.TryGetProperty(
                "outputs",
                out var outputsElement))
        {
            return Array.Empty<ArtimationWorkflowOutput>();
        }

        if (
            outputsElement.ValueKind !=
                JsonValueKind.Array)
        {
            throw Validation(
                "artimation.workflow.outputs.invalid",
                "Workflow outputs must be an array.");
        }

        var outputs =
            new List<ArtimationWorkflowOutput>();

        var names =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (
            var item in
            outputsElement.EnumerateArray())
        {
            if (
                outputs.Count >=
                    ArtimationWorkflowLimits.MaxOutputs)
            {
                throw Validation(
                    "artimation.workflow.outputs.limit",
                    $"Workflow cannot contain more than {ArtimationWorkflowLimits.MaxOutputs} outputs.");
            }

            if (
                item.ValueKind !=
                    JsonValueKind.Object)
            {
                throw Validation(
                    "artimation.workflow.output.invalid",
                    "Workflow output must be an object.");
            }

            var name =
                RequireIdentifier(
                    item,
                    "name");

            if (!names.Add(name))
            {
                throw Validation(
                    "artimation.workflow.output.duplicate",
                    $"Workflow output '{name}' is duplicated.");
            }

            var type =
                RequireString(
                    item,
                    "type",
                    64);

            if (
                !ArtimationWorkflowValueTypes.All.Contains(
                    type))
            {
                throw Validation(
                    "artimation.workflow.output.type.invalid",
                    $"Workflow output '{name}' has unsupported type '{type}'.");
            }

            var source =
                RequireString(
                    item,
                    "source",
                    512);

            outputs.Add(
                new ArtimationWorkflowOutput(
                    Name:
                        name,
                    Type:
                        type,
                    Source:
                        source));
        }

        return outputs
            .OrderBy(
                value => value.Name,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static IReadOnlyList<ArtimationExecutableNode>
        ParseNodes(
            JsonElement root)
    {
        if (
            !root.TryGetProperty(
                "nodes",
                out var nodesElement) ||
            nodesElement.ValueKind !=
                JsonValueKind.Array)
        {
            throw Validation(
                "artimation.workflow.nodes.required",
                "Workflow nodes array is required.");
        }

        var nodes =
            new List<ArtimationExecutableNode>();

        var ids =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (
            var nodeElement in
            nodesElement.EnumerateArray())
        {
            if (
                nodes.Count >=
                    ArtimationWorkflowLimits.MaxNodes)
            {
                throw Validation(
                    "artimation.workflow.nodes.limit",
                    $"Workflow cannot contain more than {ArtimationWorkflowLimits.MaxNodes} nodes.");
            }

            if (
                nodeElement.ValueKind !=
                    JsonValueKind.Object)
            {
                throw Validation(
                    "artimation.workflow.node.invalid",
                    "Workflow node must be an object.");
            }

            var id =
                RequireIdentifier(
                    nodeElement,
                    "id");

            if (!ids.Add(id))
            {
                throw Validation(
                    "artimation.workflow.node.duplicate",
                    $"Workflow node '{id}' is duplicated.");
            }

            var type =
                RequireString(
                    nodeElement,
                    "type",
                    64);

            if (
                !ArtimationWorkflowNodeTypes.Authored.Contains(
                    type))
            {
                throw Validation(
                    "artimation.workflow.node.type.invalid",
                    $"Workflow node '{id}' has unsupported type '{type}'.");
            }

            var failureBehavior =
                OptionalString(
                    nodeElement,
                    "failureBehavior",
                    ArtimationWorkflowFailureBehaviors.Stop,
                    64);

            if (
                !ArtimationWorkflowFailureBehaviors.All.Contains(
                    failureBehavior))
            {
                throw Validation(
                    "artimation.workflow.failure_behavior.invalid",
                    $"Workflow node '{id}' has unsupported failure behavior '{failureBehavior}'.");
            }

            ValidateNodeShape(
                id,
                type,
                failureBehavior,
                nodeElement);

            var successors =
                CollectSuccessors(
                    type,
                    failureBehavior,
                    nodeElement);

            var dependencies =
                CollectDependencies(
                    type,
                    nodeElement);

            nodes.Add(
                new ArtimationExecutableNode(
                    Id:
                        id,
                    Type:
                        type,
                    FailureBehavior:
                        failureBehavior,
                    ConfigurationJson:
                        ArtimationFingerprint.CanonicalizeJson(
                            nodeElement.GetRawText()),
                    Successors:
                        successors,
                    Dependencies:
                        dependencies));
        }

        if (nodes.Count == 0)
        {
            throw Validation(
                "artimation.workflow.nodes.empty",
                "Workflow must contain at least one node.");
        }

        return nodes
            .OrderBy(
                value => value.Id,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static void ValidateNodeShape(
        string id,
        string type,
        string failureBehavior,
        JsonElement node)
    {
        if (
            string.Equals(
                failureBehavior,
                ArtimationWorkflowFailureBehaviors.Fallback,
                StringComparison.Ordinal))
        {
            _ =
                RequireIdentifier(
                    node,
                    "failureNodeId");
        }

        _ =
            OptionalIdentifierArray(
                node,
                "next",
                0,
                ArtimationWorkflowLimits.MaxSequenceChildren);

        switch (type)
        {
            case ArtimationWorkflowNodeTypes.Action:
                _ =
                    RequireStableKey(
                        node,
                        "actionType");
                break;

            case ArtimationWorkflowNodeTypes.Sequence:
                _ =
                    RequireIdentifierArray(
                        node,
                        "children",
                        1,
                        ArtimationWorkflowLimits.MaxSequenceChildren);
                break;

            case ArtimationWorkflowNodeTypes.Condition:
                _ =
                    RequireString(
                        node,
                        "expression",
                        4000);
                _ =
                    RequireIdentifier(
                        node,
                        "trueNode");
                _ =
                    RequireIdentifier(
                        node,
                        "falseNode");
                break;

            case ArtimationWorkflowNodeTypes.Switch:
                _ =
                    RequireString(
                        node,
                        "expression",
                        4000);
                ValidateSwitchCases(
                    node);
                break;

            case ArtimationWorkflowNodeTypes.Validation:
                _ =
                    RequireStableKey(
                        node,
                        "validator");
                break;

            case ArtimationWorkflowNodeTypes.Retry:
                _ =
                    RequireIdentifier(
                        node,
                        "targetNode");
                _ =
                    RequireInt(
                        node,
                        "maxAttempts",
                        1,
                        ArtimationWorkflowLimits.MaxRetryAttempts);
                _ =
                    RequireInt(
                        node,
                        "baseDelaySeconds",
                        0,
                        ArtimationWorkflowLimits.MaxRetryBaseDelaySeconds);
                break;

            case ArtimationWorkflowNodeTypes.AttemptGroup:
                _ =
                    RequireIdentifierArray(
                        node,
                        "attempts",
                        1,
                        ArtimationWorkflowLimits.MaxAttemptsPerGroup);
                break;

            case ArtimationWorkflowNodeTypes.Fallback:
                _ =
                    RequireIdentifier(
                        node,
                        "primaryNode");
                _ =
                    RequireIdentifierArray(
                        node,
                        "fallbackNodes",
                        1,
                        ArtimationWorkflowLimits.MaxFallbacks);
                break;

            case ArtimationWorkflowNodeTypes.ForEach:
                _ =
                    RequireString(
                        node,
                        "source",
                        512);
                _ =
                    RequireIdentifier(
                        node,
                        "itemVariable");
                _ =
                    RequireIdentifier(
                        node,
                        "bodyNode");
                _ =
                    RequireInt(
                        node,
                        "maxItems",
                        1,
                        ArtimationWorkflowLimits.MaxForEachItems);
                break;

            case ArtimationWorkflowNodeTypes.RepeatUntil:
                _ =
                    RequireString(
                        node,
                        "condition",
                        4000);
                _ =
                    RequireIdentifier(
                        node,
                        "bodyNode");
                _ =
                    RequireInt(
                        node,
                        "maxIterations",
                        1,
                        ArtimationWorkflowLimits.MaxRepeatIterations);
                break;

            case ArtimationWorkflowNodeTypes.Parallel:
                var branches =
                    RequireIdentifierArray(
                        node,
                        "branches",
                        2,
                        ArtimationWorkflowLimits.MaxParallelBranches);

                var maxDegree =
                    RequireInt(
                        node,
                        "maxDegreeOfParallelism",
                        1,
                        ArtimationWorkflowLimits.MaxDegreeOfParallelism);

                if (maxDegree > branches.Count)
                {
                    throw Validation(
                        "artimation.workflow.parallel.degree.invalid",
                        $"Workflow node '{id}' parallel degree cannot exceed branch count.");
                }

                _ =
                    RequireIdentifier(
                        node,
                        "joinNode");
                break;

            case ArtimationWorkflowNodeTypes.Join:
                _ =
                    RequireIdentifierArray(
                        node,
                        "sourceNodes",
                        2,
                        ArtimationWorkflowLimits.MaxParallelBranches);

                var mode =
                    RequireString(
                        node,
                        "mode",
                        16);

                if (
                    !string.Equals(
                        mode,
                        "All",
                        StringComparison.Ordinal) &&
                    !string.Equals(
                        mode,
                        "Any",
                        StringComparison.Ordinal))
                {
                    throw Validation(
                        "artimation.workflow.join.mode.invalid",
                        $"Workflow node '{id}' join mode must be All or Any.");
                }

                break;

            default:
                throw Validation(
                    "artimation.workflow.node.type.invalid",
                    $"Workflow node '{id}' has unsupported type '{type}'.");
        }
    }

    private static IReadOnlyList<string> CollectSuccessors(
        string type,
        string failureBehavior,
        JsonElement node)
    {
        var result =
            new List<string>();

        var seen =
            new HashSet<string>(
                StringComparer.Ordinal);

        void Add(
            string value)
        {
            if (seen.Add(value))
            {
                result.Add(value);
            }
        }

        foreach (
            var next in
            OptionalIdentifierArray(
                node,
                "next",
                0,
                ArtimationWorkflowLimits.MaxSequenceChildren))
        {
            Add(next);
        }

        if (
            string.Equals(
                failureBehavior,
                ArtimationWorkflowFailureBehaviors.Fallback,
                StringComparison.Ordinal))
        {
            Add(
                RequireIdentifier(
                    node,
                    "failureNodeId"));
        }

        switch (type)
        {
            case ArtimationWorkflowNodeTypes.Sequence:
                foreach (
                    var child in
                    RequireIdentifierArray(
                        node,
                        "children",
                        1,
                        ArtimationWorkflowLimits.MaxSequenceChildren))
                {
                    Add(child);
                }

                break;

            case ArtimationWorkflowNodeTypes.Condition:
                Add(
                    RequireIdentifier(
                        node,
                        "trueNode"));
                Add(
                    RequireIdentifier(
                        node,
                        "falseNode"));
                break;

            case ArtimationWorkflowNodeTypes.Switch:
                foreach (
                    var target in
                    ReadSwitchTargets(
                        node))
                {
                    Add(target);
                }

                break;

            case ArtimationWorkflowNodeTypes.Retry:
                Add(
                    RequireIdentifier(
                        node,
                        "targetNode"));
                break;

            case ArtimationWorkflowNodeTypes.AttemptGroup:
                foreach (
                    var attempt in
                    RequireIdentifierArray(
                        node,
                        "attempts",
                        1,
                        ArtimationWorkflowLimits.MaxAttemptsPerGroup))
                {
                    Add(attempt);
                }

                break;

            case ArtimationWorkflowNodeTypes.Fallback:
                Add(
                    RequireIdentifier(
                        node,
                        "primaryNode"));

                foreach (
                    var fallback in
                    RequireIdentifierArray(
                        node,
                        "fallbackNodes",
                        1,
                        ArtimationWorkflowLimits.MaxFallbacks))
                {
                    Add(fallback);
                }

                break;

            case ArtimationWorkflowNodeTypes.ForEach:
            case ArtimationWorkflowNodeTypes.RepeatUntil:
                Add(
                    RequireIdentifier(
                        node,
                        "bodyNode"));
                break;

            case ArtimationWorkflowNodeTypes.Parallel:
                foreach (
                    var branch in
                    RequireIdentifierArray(
                        node,
                        "branches",
                        2,
                        ArtimationWorkflowLimits.MaxParallelBranches))
                {
                    Add(branch);
                }

                Add(
                    RequireIdentifier(
                        node,
                        "joinNode"));
                break;
        }

        return result;
    }

    private static IReadOnlyList<string> CollectDependencies(
        string type,
        JsonElement node)
    {
        if (
            !string.Equals(
                type,
                ArtimationWorkflowNodeTypes.Join,
                StringComparison.Ordinal))
        {
            return Array.Empty<string>();
        }

        return RequireIdentifierArray(
            node,
            "sourceNodes",
            2,
            ArtimationWorkflowLimits.MaxParallelBranches);
    }

    private static void ValidateGraph(
        string entryNodeId,
        IReadOnlyList<ArtimationExecutableNode> nodes)
    {
        var byId =
            nodes.ToDictionary(
                value => value.Id,
                StringComparer.Ordinal);

        if (!byId.ContainsKey(entryNodeId))
        {
            throw Validation(
                "artimation.workflow.entry.missing",
                $"Workflow entry node '{entryNodeId}' does not exist.");
        }

        foreach (var node in nodes)
        {
            foreach (
                var reference in
                node.Successors.Concat(
                    node.Dependencies))
            {
                if (!byId.ContainsKey(reference))
                {
                    throw Validation(
                        "artimation.workflow.reference.missing",
                        $"Workflow node '{node.Id}' references missing node '{reference}'.");
                }
            }
        }

        var visitState =
            new Dictionary<string, int>(
                StringComparer.Ordinal);

        var memoDepth =
            new Dictionary<string, int>(
                StringComparer.Ordinal);

        int Visit(
            string id)
        {
            if (
                visitState.TryGetValue(
                    id,
                    out var state))
            {
                if (state == 1)
                {
                    throw Validation(
                        "artimation.workflow.cycle.invalid",
                        $"Workflow contains an unstructured cycle involving '{id}'.");
                }

                if (
                    state == 2 &&
                    memoDepth.TryGetValue(
                        id,
                        out var knownDepth))
                {
                    return knownDepth;
                }
            }

            visitState[id] = 1;

            var maxChildDepth = 0;

            foreach (
                var successor in
                byId[id].Successors)
            {
                maxChildDepth =
                    Math.Max(
                        maxChildDepth,
                        Visit(successor));
            }

            var depth =
                checked(
                    maxChildDepth + 1);

            if (
                depth >
                    ArtimationWorkflowLimits.MaxGraphDepth)
            {
                throw Validation(
                    "artimation.workflow.depth.limit",
                    $"Workflow graph depth cannot exceed {ArtimationWorkflowLimits.MaxGraphDepth}.");
            }

            visitState[id] = 2;
            memoDepth[id] = depth;

            return depth;
        }

        _ =
            Visit(
                entryNodeId);

        var reachable =
            visitState
                .Where(
                    pair => pair.Value == 2)
                .Select(
                    pair => pair.Key)
                .ToHashSet(
                    StringComparer.Ordinal);

        var unreachable =
            byId.Keys
                .Where(
                    id => !reachable.Contains(id))
                .OrderBy(
                    id => id,
                    StringComparer.Ordinal)
                .ToArray();

        if (unreachable.Length != 0)
        {
            throw Validation(
                "artimation.workflow.node.unreachable",
                "Workflow contains unreachable nodes: " +
                string.Join(
                    ", ",
                    unreachable));
        }
    }

    private static void ValidateSwitchCases(
        JsonElement node)
    {
        if (
            !node.TryGetProperty(
                "cases",
                out var cases) ||
            cases.ValueKind !=
                JsonValueKind.Object)
        {
            throw Validation(
                "artimation.workflow.switch.cases.required",
                "Switch node requires a cases object.");
        }

        var count = 0;

        foreach (
            var item in
            cases.EnumerateObject())
        {
            count++;

            if (
                count >
                    ArtimationWorkflowLimits.MaxSwitchCases)
            {
                throw Validation(
                    "artimation.workflow.switch.cases.limit",
                    $"Switch cannot contain more than {ArtimationWorkflowLimits.MaxSwitchCases} cases.");
            }

            if (
                item.Value.ValueKind !=
                    JsonValueKind.String)
            {
                throw Validation(
                    "artimation.workflow.switch.case.invalid",
                    "Switch case targets must be node identifiers.");
            }

            ValidateIdentifier(
                item.Value.GetString(),
                "switch case target");
        }

        if (count == 0)
        {
            throw Validation(
                "artimation.workflow.switch.cases.empty",
                "Switch node requires at least one case.");
        }

        if (
            node.TryGetProperty(
                "defaultNode",
                out var defaultNode))
        {
            if (
                defaultNode.ValueKind !=
                    JsonValueKind.String)
            {
                throw Validation(
                    "artimation.workflow.switch.default.invalid",
                    "Switch default node must be a node identifier.");
            }

            ValidateIdentifier(
                defaultNode.GetString(),
                "switch default target");
        }
    }

    private static IReadOnlyList<string> ReadSwitchTargets(
        JsonElement node)
    {
        ValidateSwitchCases(
            node);

        var values =
            new List<string>();

        var seen =
            new HashSet<string>(
                StringComparer.Ordinal);

        var cases =
            node.GetProperty(
                "cases");

        foreach (
            var item in
            cases.EnumerateObject())
        {
            var value =
                item.Value.GetString()!;

            if (seen.Add(value))
            {
                values.Add(value);
            }
        }

        if (
            node.TryGetProperty(
                "defaultNode",
                out var defaultNode))
        {
            var value =
                defaultNode.GetString()!;

            if (seen.Add(value))
            {
                values.Add(value);
            }
        }

        return values;
    }

    private static IReadOnlyList<string> RequireIdentifierArray(
        JsonElement parent,
        string propertyName,
        int minimum,
        int maximum)
    {
        if (
            !parent.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind !=
                JsonValueKind.Array)
        {
            throw Validation(
                "artimation.workflow.array.required",
                $"'{propertyName}' must be an array.");
        }

        return ReadIdentifierArray(
            element,
            propertyName,
            minimum,
            maximum);
    }

    private static IReadOnlyList<string> OptionalIdentifierArray(
        JsonElement parent,
        string propertyName,
        int minimum,
        int maximum)
    {
        if (
            !parent.TryGetProperty(
                propertyName,
                out var element))
        {
            return Array.Empty<string>();
        }

        if (
            element.ValueKind !=
                JsonValueKind.Array)
        {
            throw Validation(
                "artimation.workflow.array.invalid",
                $"'{propertyName}' must be an array.");
        }

        return ReadIdentifierArray(
            element,
            propertyName,
            minimum,
            maximum);
    }

    private static IReadOnlyList<string> ReadIdentifierArray(
        JsonElement element,
        string propertyName,
        int minimum,
        int maximum)
    {
        var values =
            new List<string>();

        var seen =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (
            var item in
            element.EnumerateArray())
        {
            if (
                item.ValueKind !=
                    JsonValueKind.String)
            {
                throw Validation(
                    "artimation.workflow.array.value.invalid",
                    $"'{propertyName}' values must be node identifiers.");
            }

            var value =
                item.GetString();

            ValidateIdentifier(
                value,
                propertyName);

            if (!seen.Add(value!))
            {
                throw Validation(
                    "artimation.workflow.array.duplicate",
                    $"'{propertyName}' contains duplicate node '{value}'.");
            }

            values.Add(
                value!);
        }

        if (
            values.Count < minimum ||
            values.Count > maximum)
        {
            throw Validation(
                "artimation.workflow.array.bounds",
                $"'{propertyName}' must contain between {minimum} and {maximum} values.");
        }

        return values;
    }

    private static string RequireIdentifier(
        JsonElement parent,
        string propertyName)
    {
        var value =
            RequireString(
                parent,
                propertyName,
                128);

        ValidateIdentifier(
            value,
            propertyName);

        return value;
    }

    private static void ValidateIdentifier(
        string? value,
        string label)
    {
        if (
            string.IsNullOrWhiteSpace(value) ||
            !IdentifierPattern.IsMatch(
                value))
        {
            throw Validation(
                "artimation.workflow.identifier.invalid",
                $"'{label}' must use a stable identifier.");
        }
    }

    private static string RequireStableKey(
        JsonElement parent,
        string propertyName)
    {
        var value =
            RequireString(
                parent,
                propertyName,
                128);

        if (!StableKeyPattern.IsMatch(value))
        {
            throw Validation(
                "artimation.workflow.key.invalid",
                $"'{propertyName}' must use a stable lowercase key.");
        }

        return value;
    }

    private static string RequireString(
        JsonElement parent,
        string propertyName,
        int maximumLength)
    {
        if (
            !parent.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind !=
                JsonValueKind.String)
        {
            throw Validation(
                "artimation.workflow.string.required",
                $"'{propertyName}' is required.");
        }

        var value =
            element
                .GetString()?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(value) ||
            value.Length > maximumLength)
        {
            throw Validation(
                "artimation.workflow.string.invalid",
                $"'{propertyName}' is invalid.");
        }

        return value;
    }

    private static string OptionalString(
        JsonElement parent,
        string propertyName,
        string defaultValue,
        int maximumLength)
    {
        if (
            !parent.TryGetProperty(
                propertyName,
                out var element))
        {
            return defaultValue;
        }

        if (
            element.ValueKind !=
                JsonValueKind.String)
        {
            throw Validation(
                "artimation.workflow.string.invalid",
                $"'{propertyName}' must be a string.");
        }

        var value =
            element
                .GetString()?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(value) ||
            value.Length > maximumLength)
        {
            throw Validation(
                "artimation.workflow.string.invalid",
                $"'{propertyName}' is invalid.");
        }

        return value;
    }

    private static bool OptionalBoolean(
        JsonElement parent,
        string propertyName,
        bool defaultValue)
    {
        if (
            !parent.TryGetProperty(
                propertyName,
                out var element))
        {
            return defaultValue;
        }

        if (
            element.ValueKind != JsonValueKind.True &&
            element.ValueKind != JsonValueKind.False)
        {
            throw Validation(
                "artimation.workflow.boolean.invalid",
                $"'{propertyName}' must be a boolean.");
        }

        return element.GetBoolean();
    }

    private static int RequireInt(
        JsonElement parent,
        string propertyName,
        int minimum,
        int maximum)
    {
        if (
            !parent.TryGetProperty(
                propertyName,
                out var element) ||
            element.ValueKind !=
                JsonValueKind.Number ||
            !element.TryGetInt32(
                out var value) ||
            value < minimum ||
            value > maximum)
        {
            throw Validation(
                "artimation.workflow.integer.invalid",
                $"'{propertyName}' must be between {minimum} and {maximum}.");
        }

        return value;
    }

    private static void RejectSecretProperties(
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (
                    var property in
                    element.EnumerateObject())
                {
                    if (
                        SecretPropertyPattern.IsMatch(
                            property.Name))
                    {
                        throw Validation(
                            "artimation.workflow.secret.invalid",
                            $"Workflow property '{property.Name}' cannot contain secret material.");
                    }

                    RejectSecretProperties(
                        property.Value);
                }

                break;

            case JsonValueKind.Array:
                foreach (
                    var item in
                    element.EnumerateArray())
                {
                    RejectSecretProperties(
                        item);
                }

                break;
        }
    }

    private static string ComputePlanFingerprint(
        ArtimationExecutablePlan plan)
    {
        var canonicalPayload =
            ArtimationFingerprint.CanonicalizeJson(
                JsonSerializer.Serialize(
                    new
                    {
                        plan.PlanSchemaVersion,
                        plan.SourceRecipeSchemaVersion,
                        plan.GraphSchemaVersion,
                        plan.RunnerType,
                        plan.ServiceType,
                        plan.EntryNodeId,
                        Variables =
                            plan.Variables,
                        Outputs =
                            plan.Outputs,
                        Nodes =
                            plan.Nodes,
                        plan.CompatibilityMode
                    }));

        var hash =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    canonicalPayload));

        return Convert
            .ToHexString(hash)
            .ToLowerInvariant();
    }

    private static ArtimationValidationException Validation(
        string code,
        string message)
    {
        return new ArtimationValidationException(
            code,
            message);
    }
}