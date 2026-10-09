using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Scripts;
using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Verifies a captured compiled plan without rewriting it. Contract fingerprint
/// binds scheduling semantics, limits and referenced catalog descriptors.
/// No historical job is silently opted into this execution contract.
/// </summary>
public sealed class ArtimationSchedulingModel
{
    internal ArtimationExecutablePlan Plan { get; }
    internal IReadOnlyDictionary<string, JsonElement> Configuration { get; }
    internal IReadOnlyDictionary<string, ArtimationWorkflowActionDescriptor> Actions { get; }
    internal ArtimationSchedulingLimits Limits { get; }
    public ArtimationScheduleBudget Budget { get; }

    private ArtimationSchedulingModel(
        ArtimationExecutablePlan plan,
        Dictionary<string, JsonElement> configuration,
        Dictionary<string, ArtimationWorkflowActionDescriptor> actions,
        ArtimationSchedulingLimits limits,
        ArtimationScheduleBudget budget)
    {
        Plan = plan; Configuration = configuration; Actions = actions; Limits = limits; Budget = budget;
    }

    public static ArtimationSchedulingModel Create(
        ArtimationExecutablePlan captured,
        ArtimationSchedulingLimits? limits = null,
        bool requireRuntimeAdapters = true)
    {
        ArgumentNullException.ThrowIfNull(captured);
        var policy = (limits ?? new ArtimationSchedulingLimits()).Validate();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(
            JsonSerializer.Serialize(captured, options), captured.Fingerprint,
            captured.RunnerType, captured.ServiceType);
        if (plan.CompatibilityMode != ArtimationWorkflowCompatibilityModes.TypedGraph)
            throw Error("legacy.adapter_required", "Legacy recipes retain their existing native execution adapter.");

        var configuration = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var node in plan.Nodes)
        {
            var canonical = ArtimationInvocationRules.CanonicalObject(node.ConfigurationJson, policy.MaximumPayloadBytes);
            using var document = JsonDocument.Parse(canonical);
            configuration.Add(node.Id, document.RootElement.Clone());
        }

        // Round-trip through the original structural compiler proves that the
        // declared edges, dependencies and configuration have not diverged.
        var variables = plan.Variables.Select(variable =>
        {
            var item = new Dictionary<string, object?>
            {
                ["name"] = variable.Name, ["type"] = variable.Type, ["required"] = variable.IsRequired
            };
            if (variable.DefaultValueJson is not null)
            {
                using var document = JsonDocument.Parse(variable.DefaultValueJson);
                item["default"] = document.RootElement.Clone();
            }
            return item;
        }).ToArray();
        var recipe = JsonSerializer.Serialize(new
        {
            graphVersion = plan.GraphSchemaVersion,
            entryNodeId = plan.EntryNodeId,
            variables,
            outputs = plan.Outputs.Select(value => new { name = value.Name, type = value.Type, source = value.Source }),
            nodes = plan.Nodes.Select(value => configuration[value.Id])
        });
        var rebuilt = ArtimationWorkflowCompiler.Compile(
            plan.SourceRecipeSchemaVersion, recipe, plan.RunnerType, plan.ServiceType).Plan;
        if (rebuilt.Fingerprint != plan.Fingerprint)
            throw Error("plan.inconsistent", "Compiled graph configuration and edge metadata disagree.");

        var actions = new Dictionary<string, ArtimationWorkflowActionDescriptor>(StringComparer.Ordinal);
        var joinOwners = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in plan.Nodes)
        {
            var c = configuration[node.Id];
            if (node.Type == ArtimationWorkflowNodeTypes.Action)
            {
                if (!c.TryGetProperty("actionVersion", out var version) || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) ||
                    !ArtimationWorkflowActionCatalog.TryGet(Text(c, "actionType"), number, out var descriptor) ||
                    descriptor is null || !descriptor.IsAuthorable || !descriptor.EnabledForPublication ||
                    !descriptor.SupportedRunnerTypes.Contains(plan.RunnerType, StringComparer.Ordinal) ||
                    !ArtimationWorkflowActionCatalog.IsServiceSupported(descriptor, plan.ServiceType))
                    throw Error("action.unavailable", "A pinned, available action and compatible runner are required.");
                if (
                    requireRuntimeAdapters &&
                    !ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter(descriptor.ActionType, descriptor.Version) &&
                    descriptor.Outputs.Any(
                        value =>
                            value.ValueType is
                                "file" or
                                "screenshot" or
                                "table"))
                {
                    throw Error(
                        "manifest.required",
                        "Binary outputs require the canonical evidence manifest adapter.");
                }
                WebRunnerFrameRules.ValidatePublication(descriptor, c);
                WebRunnerBoundedCaptureRules.ValidatePublication(descriptor, c);
                WebRunnerInteractionRules.ValidatePublicationChoices(descriptor.ActionType, c);
                WebRunnerDownloadRules.ValidatePublicationChoices(descriptor.ActionType, c);
                if (descriptor.ActionType == "script.powershell")
                    _ = ArtimationPowerShellActionBindingRules.ParseWorkflowNode(c);
                // Copy catalog collections to avoid caller mutation through IReadOnlyList.
                actions[node.Id] = descriptor with
                {
                    Inputs = descriptor.Inputs.ToArray(), Outputs = descriptor.Outputs.ToArray(),
                    SupportedRunnerTypes = descriptor.SupportedRunnerTypes.ToArray(),
                    ServiceTypePrefixes = descriptor.ServiceTypePrefixes.ToArray()
                };
                if (c.TryGetProperty("timeoutSeconds", out var timeout) &&
                    (timeout.ValueKind != JsonValueKind.Number || !timeout.TryGetInt32(out var seconds) || seconds < 1 || seconds > descriptor.MaximumTimeoutSeconds))
                    throw Error("timeout.invalid", "Action timeout is outside its catalog limit.");
            }
            if (node.Type is ArtimationWorkflowNodeTypes.Condition or ArtimationWorkflowNodeTypes.Switch)
                ArtimationBoundedExpression.Validate(Text(c, "expression"));
            if (node.Type == ArtimationWorkflowNodeTypes.RepeatUntil)
            {
                ArtimationBoundedExpression.Validate(Text(c, "condition"));
                if (!c.TryGetProperty("timeoutSeconds", out var timeout) || timeout.ValueKind != JsonValueKind.Number || !timeout.TryGetInt32(out var seconds) ||
                    seconds < 1 || seconds > policy.MaximumExecutionSeconds)
                    throw Error("loop.timeout.required", "Repeat Until requires a bounded timeoutSeconds.");
            }
            if (node.Type == ArtimationWorkflowNodeTypes.Validation)
                ArtimationSchedulingValidation.ValidateDefinition(c);
            if (node.Type is ArtimationWorkflowNodeTypes.AttemptGroup or ArtimationWorkflowNodeTypes.Fallback)
            {
                if (!c.TryGetProperty("accept", out var accept))
                    throw Error("accept.required", "First Valid Output requires an explicit versioned acceptance validator.");
                ArtimationSchedulingValidation.ValidateDefinition(accept);
            }
            if (node.Type == ArtimationWorkflowNodeTypes.Parallel)
            {
                var join = Text(c, "joinNode");
                if (!joinOwners.Add(join)) throw Error("join.owner", "A join must have one parallel owner.");
                var j = configuration[join];
                if (Text(j, "type") != ArtimationWorkflowNodeTypes.Join ||
                    !Ids(c, "branches").ToHashSet(StringComparer.Ordinal).SetEquals(Ids(j, "sourceNodes")))
                    throw Error("join.sources", "Join sources must exactly match their owner's branch roots.");
                if (Int(c, "maxDegreeOfParallelism") > policy.MaximumConcurrency)
                    throw Error("parallel.limit", "Parallel degree exceeds the selected execution policy.");
            }
        }
        if (plan.Nodes.Any(value => value.Type == ArtimationWorkflowNodeTypes.Join && !joinOwners.Contains(value.Id)))
            throw Error("join.owner", "A standalone join has no parallel owner.");

        var knownOutputs = actions.Keys.Select(key => "outputs." + key).ToHashSet(StringComparer.Ordinal);
        knownOutputs.Add("outputs.last");
        var loopLocals = new HashSet<string>(new[] { "locals.index", "locals.iteration" }, StringComparer.Ordinal);
        foreach (var node in plan.Nodes)
        {
            var c = configuration[node.Id];
            if (node.Id == "last") throw Error("output.reserved", "The last output namespace is reserved.");
            if (c.TryGetProperty("outputKey", out var outputKey))
            {
                var key = outputKey.GetString();
                if (string.IsNullOrWhiteSpace(key) || key == "last" ||
                    !knownOutputs.Add("outputs." + key))
                    throw Error("output.alias", "Output alias conflicts with a declared output namespace.");
            }
            if (node.Type == "for-each") loopLocals.Add("locals." + Text(c, "itemVariable"));
            if (node.Type is "attempt-group" or "fallback")
            {
                knownOutputs.Add("outputs." + node.Id + ".method");
                var exhausted = Text(c, "onExhausted", "Stop");
                if (exhausted is not ("Stop" or "ManualReview"))
                    throw Error("review.policy", "Unsupported exhaustion policy.");
                if (c.TryGetProperty("outputMap", out var map))
                {
                    if (map.ValueKind != JsonValueKind.Object)
                        throw Error("output.map", "Normalized outputs require an object map.");
                    foreach (var mapping in map.EnumerateObject())
                    {
                        if (string.IsNullOrWhiteSpace(mapping.Name) || mapping.Name.Length > 128 ||
                            mapping.Name == "last" || !knownOutputs.Add("outputs." + mapping.Name))
                            throw Error("output.alias", "Normalized output namespace conflicts with another producer.");
                        if (mapping.Value.ValueKind != JsonValueKind.String)
                            throw Error("output.map", "Normalized output mappings require bounded expressions.");
                    }
                }
            }
            if (node.Type == "parallel") knownOutputs.Add("outputs." + node.Id + ".branch");
        }

        void Reference(string reference)
        {
            if (reference.StartsWith("variables.", StringComparison.Ordinal))
            {
                var declaration = plan.Variables.OrderByDescending(value => value.Name.Length).FirstOrDefault(value =>
                    reference == "variables." + value.Name ||
                    reference.StartsWith("variables." + value.Name + ".", StringComparison.Ordinal));
                if (declaration is null)
                    throw Error("reference.undeclared", "Expression references an undeclared workflow variable.");
                if (reference != "variables." + declaration.Name && declaration.Type != "json")
                    throw Error("reference.type", "Only JSON variables expose nested properties.");
            }
            else if (reference.StartsWith("outputs.", StringComparison.Ordinal))
            {
                if (!knownOutputs.Any(root => reference == root || reference.StartsWith(root + ".", StringComparison.Ordinal)))
                    throw Error("reference.undeclared", "Expression references an undeclared workflow output.");
            }
            else if (reference.StartsWith("locals.", StringComparison.Ordinal))
            {
                if (!loopLocals.Any(root => reference == root || reference.StartsWith(root + ".", StringComparison.Ordinal)))
                    throw Error("reference.undeclared", "Expression references an undeclared loop local.");
            }
            else throw Error("reference.invalid", "Only declared scoped references are supported.");
        }
        void Expression(string expression)
        {
            if (expression.StartsWith("{{", StringComparison.Ordinal) && expression.EndsWith("}}", StringComparison.Ordinal))
                expression = expression[2..^2].Trim();
            foreach (var reference in ArtimationBoundedExpression.References(expression)) Reference(reference);
        }
        void Validator(JsonElement value)
        {
            Expression(Text(value, Text(value, "validator") == "expression.boolean" ? "expression" : "source"));
        }
        foreach (var node in plan.Nodes)
        {
            var c = configuration[node.Id];
            if (node.Type is "condition" or "switch") Expression(Text(c, "expression"));
            if (node.Type == "for-each") Expression(Text(c, "source"));
            if (node.Type == "repeat-until") Expression(Text(c, "condition"));
            if (node.Type == "validation") Validator(c);
            if (node.Type is "attempt-group" or "fallback")
            {
                var accept = c.GetProperty("accept");
                Validator(accept);
                var expression = Text(accept, Text(accept, "validator") == "expression.boolean" ? "expression" : "source");
                if (expression.StartsWith("{{", StringComparison.Ordinal) && expression.EndsWith("}}", StringComparison.Ordinal))
                    expression = expression[2..^2].Trim();
                if (!ArtimationBoundedExpression.References(expression).Any(reference =>
                    reference == "outputs.last" || reference.StartsWith("outputs.last.", StringComparison.Ordinal)))
                    throw Error("accept.source", "First Valid Output must validate the current method's output.");
            }
            if (c.TryGetProperty("outputMap", out var map))
                foreach (var mapping in map.EnumerateObject()) Expression(mapping.Value.GetString()!);
            if (!actions.TryGetValue(node.Id, out var action)) continue;
            foreach (var input in action.Inputs)
            {
                if (!c.TryGetProperty(input.Name, out var value))
                {
                    if (input.Required) throw Error("input.required", "A required action input is missing.");
                    continue;
                }
                var values = action.ActionType == "script.powershell" && input.Name == "parameters"
                    ? value.EnumerateObject().Select(parameter => parameter.Value)
                    : new[] { value };
                foreach (var boundValue in values)
                {
                    if (boundValue.ValueKind == JsonValueKind.Object && boundValue.TryGetProperty("$ref", out var typedReference))
                    {
                        if (boundValue.EnumerateObject().Count() != 1 || typedReference.ValueKind != JsonValueKind.String)
                            throw Error("reference.invalid", "A reference object must contain only $ref.");
                        Reference(typedReference.GetString()!);
                    }
                    else if (boundValue.ValueKind == JsonValueKind.String && boundValue.GetString()!.Contains("{{", StringComparison.Ordinal))
                    {
                        var text = boundValue.GetString()!;
                        if (!text.StartsWith("{{", StringComparison.Ordinal) || !text.EndsWith("}}", StringComparison.Ordinal))
                            throw Error("reference.interpolation", "Input references must occupy the entire value.");
                        Reference(text[2..^2].Trim());
                    }
                    else if (boundValue.ValueKind != JsonValueKind.Null && !ArtimationSchedulingValues.MatchesType(boundValue, input.ValueType))
                        throw Error("input.type", "Literal input has the wrong declared type.");
                }
            }
        }
        foreach (var output in plan.Outputs)
        {
            var reference = output.Source;
            if (!reference.StartsWith("outputs.", StringComparison.Ordinal) &&
                !reference.StartsWith("variables.", StringComparison.Ordinal)) reference = "outputs." + reference;
            Reference(reference);
        }

        // Conservative algebraic expansion: no enumeration of multiplied loops.
        var memo = new Dictionary<(string, string?), (long Actions, long Visits)>();
        (long Actions, long Visits) Bound(string id, string? barrier = null)
        {
            if (id == barrier) return (0, 0);
            if (memo.TryGetValue((id, barrier), out var known)) return known;
            var c = configuration[id];
            var type = Text(c, "type");
            (long Actions, long Visits) result = (type == "action" ? 1 : 0, 1);
            (long Actions, long Visits) Sum(IEnumerable<string> ids, string? stop = null)
            {
                (long Actions, long Visits) sum = (0, 0);
                foreach (var child in ids) sum = Add(sum, Bound(child, stop));
                return sum;
            }
            var body = type switch
            {
                "sequence" => Sum(Ids(c, "children"), barrier),
                "condition" => Max(Bound(Text(c, "trueNode"), barrier), Bound(Text(c, "falseNode"), barrier)),
                "switch" => c.GetProperty("cases").EnumerateObject()
                    .Select(value => Bound(value.Value.GetString()!, barrier))
                    .Concat(c.TryGetProperty("defaultNode", out var d) ? new[] { Bound(d.GetString()!, barrier) } :
                        Array.Empty<(long Actions, long Visits)>()).Aggregate((a, b) => Max(a, b)),
                "retry" => Multiply(Bound(Text(c, "targetNode"), barrier), Int(c, "maxAttempts")),
                "attempt-group" => Sum(Ids(c, "attempts"), barrier),
                "fallback" => Sum(new[] { Text(c, "primaryNode") }.Concat(Ids(c, "fallbackNodes")), barrier),
                "for-each" => Multiply(Bound(Text(c, "bodyNode"), barrier), Int(c, "maxItems")),
                "repeat-until" => Multiply(Bound(Text(c, "bodyNode"), barrier), Int(c, "maxIterations")),
                "parallel" => Add(Sum(Ids(c, "branches"), Text(c, "joinNode")),
                    Bound(Text(c, "joinNode"), barrier)),
                _ => (0L, 0L)
            };
            result = Add(result, body);
            if (Text(c, "failureBehavior", "Stop") == "Fallback")
                result = Add(result, Bound(Text(c, "failureNodeId"), barrier));
            result = Add(result, Sum(Ids(c, "next"), barrier));
            if (result.Actions > policy.MaximumInvocations || result.Visits > policy.MaximumNodeVisits)
                throw Error("budget.exceeded", "Nested control flow exceeds the selected aggregate execution budget.");
            memo[(id, barrier)] = result;
            return result;
        }
        static (long Actions, long Visits) Add((long Actions, long Visits) a, (long Actions, long Visits) b) =>
            (checked(a.Actions + b.Actions), checked(a.Visits + b.Visits));
        static (long Actions, long Visits) Multiply((long Actions, long Visits) a, int b) =>
            (checked(a.Actions * b), checked(a.Visits * b));
        static (long Actions, long Visits) Max((long Actions, long Visits) a, (long Actions, long Visits) b) =>
            (Math.Max(a.Actions, b.Actions), Math.Max(a.Visits, b.Visits));
        var bound = Bound(plan.EntryNodeId);
        var fingerprint = ContractFingerprint(plan, policy, actions);

        return new ArtimationSchedulingModel(plan, configuration, actions, policy,
            new ArtimationScheduleBudget(bound.Actions, bound.Visits, fingerprint));
    }

    // Contract v1 included the palette-only IsPrimaryAuthoring flag. These two
    // deployed catalog snapshots predate hiding Screenshot v4, then Click v3. Reconstruct only those known presentation bits;
    // action schemas, timeouts, authority, plan and limits still match exactly.
    internal ArtimationSchedulingModel WithHistoricalPalette(int revision)
    {
        if (revision is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(revision));
        var historical = Actions.ToDictionary(pair => pair.Key, pair =>
        {
            var action = pair.Value;
            var wasPrimary = action.ActionType == "browser.click" && action.Version == 3 ||
                revision == 1 && action.ActionType == "browser.screenshot" && action.Version == 4;
            return wasPrimary ? action with { IsPrimaryAuthoring = true } : action;
        }, StringComparer.Ordinal);
        return new ArtimationSchedulingModel(Plan, Configuration.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal), Actions.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal), Limits,
            Budget with { ExecutionContractFingerprint = ContractFingerprint(Plan, Limits, historical) });
    }

    private static string ContractFingerprint(ArtimationExecutablePlan plan, ArtimationSchedulingLimits policy,
        IReadOnlyDictionary<string, ArtimationWorkflowActionDescriptor> actions) =>
        ArtimationInvocationRules.Hash(ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(new
        {
            contract = ArtimationSchedulingContract.Version,
            plan = plan.Fingerprint,
            limits = policy,
            actions = actions.OrderBy(value => value.Key, StringComparer.Ordinal)
                .Select(value => new { node = value.Key, descriptor = value.Value })
        })));
    internal static string Text(JsonElement c, string key, string? fallback = null)
    {
        if (!c.TryGetProperty(key, out var value))
            return fallback ?? throw Error("configuration.invalid", "Required text configuration is missing.");
        if (value.ValueKind != JsonValueKind.String)
            throw Error("configuration.invalid", "Text configuration has an invalid JSON type.");
        return value.GetString()!;
    }
    internal static int Int(JsonElement c, string key) =>
        c.GetProperty(key).GetInt32();
    internal static string[] Ids(JsonElement c, string key) =>
        c.TryGetProperty(key, out var value)
            ? value.EnumerateArray().Select(item => item.GetString()!).ToArray() : Array.Empty<string>();
    private static ArtimationValidationException Error(string suffix, string message) =>
        ArtimationSchedulingErrors.Invalid(suffix, message);
}
