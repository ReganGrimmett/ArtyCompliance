using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Artimation.Recording;

public static class ArtimationRecordingRules
{
    public const int MaximumActions = 200;
    public const int MaximumLifetimeMinutes = 15;
    private static readonly Regex VariableName = new("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.CultureInvariant);
    private static readonly HashSet<string> SupportedActions = new(StringComparer.Ordinal)
    {
        "browser.navigate", "browser.click", "browser.conditional-access.open-setting", "browser.page-zoom", "browser.fill", "browser.wait", "browser.find", "browser.wait-state",
        "browser.wait-load", "browser.scroll", "browser.clear", "browser.keyboard",
        "browser.hover", "browser.double-click", "browser.select-option"
    };
    public static IReadOnlyList<ArtimationWorkflowActionDescriptor> ActionDescriptors { get; } = ArtimationWorkflowActionCatalog.All
        .Where(value => SupportedActions.Contains(value.ActionType) && value.IsPrimaryAuthoring).ToArray();
    private static readonly HashSet<string> SensitiveQueryKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "access_token", "id_token", "refresh_token", "client_secret", "password", "token", "code"
    };

    public static void ValidateContext(ArtimationRecordingContext context, DateTime nowUtc)
    {
        if (context is null || context.AllowedHosts is null || nowUtc.Kind != DateTimeKind.Utc || context.CreatedAtUtc.Kind != DateTimeKind.Utc ||
            context.ExpiresAtUtc.Kind != DateTimeKind.Utc || context.CreatedAtUtc > nowUtc.AddSeconds(5) ||
            context.ExpiresAtUtc <= nowUtc || context.ExpiresAtUtc <= context.CreatedAtUtc ||
            context.ExpiresAtUtc > context.CreatedAtUtc.AddMinutes(MaximumLifetimeMinutes) ||
            new[] { context.SessionId, context.ActorUserId, context.ActorOrganizationId, context.TargetOrganizationId,
                context.RecipeOwnerOrganizationId, context.RecipeDefinitionId, context.DraftConcurrencyToken,
                context.ConnectionId, context.ConnectionVersionId }.Any(id => id == Guid.Empty) ||
            context.ActorOrganizationId != context.TargetOrganizationId ||
            context.RecipeOwnerOrganizationId != context.TargetOrganizationId ||
            !ArtimationGovernanceRules.IsSha256(context.ConnectionFingerprint))
            throw Invalid();
        _ = WebRunnerRules.NormalizeAllowedHosts(context.AllowedHosts);
        var normalized = ArtimationGovernanceRules.NormalizeConnectionDraft(context.ServiceType,
            new(context.CloudEnvironment, ArtimationAuthenticationModes.None, null, context.AllowedHosts, [], [], [], "{}"));
        if (ArtimationGovernanceRules.NormalizeServiceType(context.ServiceType) != context.ServiceType ||
            normalized.CloudEnvironment != context.CloudEnvironment) throw Invalid();
    }

    public static string NormalizeInputs(ArtimationRecordingContext context, ArtimationRecordedAction action)
    {
        if (action is null || action.ClientEventId == Guid.Empty || action.Sequence is < 1 or > MaximumActions ||
            !SupportedActions.Contains(action.ActionType) || action.ActionVersion < 1 ||
            !ArtimationWorkflowActionCatalog.TryGet(action.ActionType, action.ActionVersion, out var descriptor) || descriptor is null)
            throw Invalid();
        var json = ArtimationInvocationRules.CanonicalObject(action.InputsJson, 8192);
        json = ArtimationGovernanceRules.NormalizeGovernedJsonObject(json, "artimation.recording.secret_invalid");
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.EnumerateObject().Select(property => property.Name).Distinct(StringComparer.Ordinal).Count() != root.EnumerateObject().Count() ||
            root.EnumerateObject().Any(property => !descriptor.Inputs.Any(input => input.Name == property.Name)))
            throw Invalid();
        foreach (var input in descriptor.Inputs)
        {
            if (!root.TryGetProperty(input.Name, out var value))
            {
                if (input.Required) throw Invalid();
                continue;
            }
            // Form values are never recorded. The designer supplies them via a named
            // variable at test/execution time; password fields never yield literal data.
            if (action.ActionType == "browser.fill" && input.Name == "value")
            {
                _ = FillVariable(value);
                continue;
            }
            if (input.ValueType == ArtimationWorkflowActionValueTypes.String)
            {
                if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()) ||
                    input.MaximumLength.HasValue && value.GetString()!.Length > input.MaximumLength.Value ||
                    value.GetString()!.Contains("{{", StringComparison.Ordinal) ||
                    input.Options is { Count: > 0 } && !input.Options.Contains(value.GetString()!, StringComparer.Ordinal))
                    throw Invalid();
            }
            else if (input.ValueType == ArtimationWorkflowActionValueTypes.Integer)
            {
                if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) ||
                    input.MinimumInteger.HasValue && number < input.MinimumInteger.Value ||
                    input.MaximumInteger.HasValue && number > input.MaximumInteger.Value)
                    throw Invalid();
            }
            else if (input.ValueType == ArtimationWorkflowActionValueTypes.Boolean)
            {
                if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw Invalid();
            }
            else throw Invalid();
        }
        if (action.ActionType == "browser.navigate")
        {
            var destination = action.ActionVersion == 2 ? root.GetProperty("destination").GetString() : root.GetProperty("url").GetString();
            if (string.Equals(destination, "Microsoft Entra", StringComparison.OrdinalIgnoreCase))
                destination = "https://entra.microsoft.com/";
            if (!Uri.TryCreate(destination, UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) || uri.UserInfo.Length != 0)
                throw Invalid();
            foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                if (SensitiveQueryKeys.Contains(Uri.UnescapeDataString(pair.Split('=')[0])))
                    throw Invalid();
        }
        ArtimationSemanticBrowserRules.ValidateBoundInputs(descriptor, root);
        if (action.ActionType == ArtimationConditionalAccessNavigationRules.ActionType &&
            action.ActionVersion == ArtimationConditionalAccessNavigationRules.GuidedVersion)
            _ = ArtimationConditionalAccessNavigationRules.Parse(root);
        if (!ArtimationWorkflowActionCatalog.IsSemanticBrowserAction(action.ActionType, action.ActionVersion))
            WebRunnerInteractionRules.ValidatePublicationChoices(action.ActionType, root);
        return json;
    }

    public static string FillVariable(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || value.EnumerateObject().Count() != 1 ||
            !value.TryGetProperty("$ref", out var reference) || reference.ValueKind != JsonValueKind.String ||
            !reference.GetString()!.StartsWith("variables.", StringComparison.Ordinal))
            throw Invalid();
        var name = reference.GetString()!["variables.".Length..];
        if (!VariableName.IsMatch(name)) throw Invalid();
        return name;
    }

    internal static ArtimationValidationException Invalid() =>
        new("artimation.recording.invalid", "Recorder context, action or concurrency is invalid or unavailable.");
}

/// <summary>
/// Server/runner-owned bounded manual recording state. A frontend event is input,
/// not execution or tenant authority. Durable persistence/transport wraps this contract.
/// </summary>
public sealed class ArtimationVisualRecordingSession
{
    private readonly ArtimationRecordingContext _context;
    private readonly string _contextFingerprint;
    private readonly TimeProvider _clock;
    private readonly List<(ArtimationRecordedAction Action, ArtimationRecordingReceipt Receipt)> _actions = [];
    private readonly Dictionary<Guid, ArtimationRecordingReceipt> _receipts = [];
    private readonly object _gate = new();
    private Guid _token = Guid.NewGuid();
    private bool _stopped;
    private string? _compiledFingerprint;

    public ArtimationVisualRecordingSession(ArtimationRecordingContext context, TimeProvider? clock = null)
    {
        _clock = clock ?? TimeProvider.System;
        ArtimationRecordingRules.ValidateContext(context, _clock.GetUtcNow().UtcDateTime);
        _context = context with { AllowedHosts = context.AllowedHosts.ToArray() };
        _contextFingerprint = ArtimationFingerprint.ComputeObject(_context);
    }

    public ArtimationRecordingSnapshot Snapshot()
    {
        lock (_gate)
            return new(_context with { AllowedHosts = _context.AllowedHosts.ToArray() }, _token, _stopped,
                _actions.Select(entry => new ArtimationRecordedEntry(entry.Action, entry.Receipt)).ToArray(), _compiledFingerprint);
    }

    public static ArtimationVisualRecordingSession Restore(
        ArtimationRecordingSnapshot snapshot, TimeProvider? clock = null)
    {
        if (snapshot is null || snapshot.Context is null || snapshot.Entries is null || snapshot.ConcurrencyToken == Guid.Empty || snapshot.Entries.Count > ArtimationRecordingRules.MaximumActions)
            throw ArtimationRecordingRules.Invalid();
        if (snapshot.CompiledRecipeFingerprint is not null &&
            (!snapshot.Stopped || !ArtimationGovernanceRules.IsSha256(snapshot.CompiledRecipeFingerprint)))
            throw ArtimationRecordingRules.Invalid();
        var session = new ArtimationVisualRecordingSession(snapshot.Context, clock);
        var tokens = new HashSet<Guid>();
        foreach (var entry in snapshot.Entries)
        {
            var action = entry?.Action;
            var receipt = entry?.Receipt;
            if (entry is null || action is null || receipt is null || action.Sequence != session._actions.Count + 1 || receipt.Sequence != action.Sequence ||
                receipt.ClientEventId != action.ClientEventId ||
                receipt.NodeId != "recorded-" + action.Sequence.ToString("D4") ||
                receipt.ConcurrencyToken == Guid.Empty || !tokens.Add(receipt.ConcurrencyToken) ||
                !session._receipts.TryAdd(action.ClientEventId, receipt) ||
                ArtimationRecordingRules.NormalizeInputs(snapshot.Context, action) != action.InputsJson ||
                ArtimationFingerprint.ComputeObject(action) != receipt.EventFingerprint)
                throw ArtimationRecordingRules.Invalid();
            session._actions.Add((action, receipt));
        }
        if (!snapshot.Stopped && snapshot.Entries.Count > 0 &&
            snapshot.ConcurrencyToken != snapshot.Entries[^1].Receipt.ConcurrencyToken)
            throw ArtimationRecordingRules.Invalid();

        session._token = snapshot.ConcurrencyToken;
        session._stopped = snapshot.Stopped;
        session._compiledFingerprint = snapshot.CompiledRecipeFingerprint;
        return session;
    }
    public Guid ConcurrencyToken { get { lock (_gate) return _token; } }

    public ArtimationRecordingReceipt Append(ArtimationRecordingContext context,
        Guid expectedConcurrencyToken, ArtimationRecordedAction action)
    {
        lock (_gate)
        {
            Validate(context);
            var json = ArtimationRecordingRules.NormalizeInputs(_context, action);
            var canonical = action with { InputsJson = json };
            var fingerprint = ArtimationFingerprint.ComputeObject(canonical);
            if (_receipts.TryGetValue(action.ClientEventId, out var prior))
            {
                if (prior.EventFingerprint != fingerprint) throw ArtimationRecordingRules.Invalid();
                return prior; // exact retry is idempotent even after token advanced
            }
            if (_stopped || expectedConcurrencyToken != _token || expectedConcurrencyToken == Guid.Empty ||
                action.Sequence != _actions.Count + 1 || _actions.Count >= ArtimationRecordingRules.MaximumActions)
                throw ArtimationRecordingRules.Invalid();
            _token = Guid.NewGuid();
            var receipt = new ArtimationRecordingReceipt(action.ClientEventId, action.Sequence,
                "recorded-" + action.Sequence.ToString("D4"), _token, fingerprint);
            _actions.Add((canonical, receipt));
            _receipts.Add(action.ClientEventId, receipt);
            return receipt;
        }
    }

    public ArtimationRecordingSnapshot Cancel(ArtimationRecordingContext context, Guid expectedConcurrencyToken)
    {
        lock (_gate)
        {
            Validate(context);
            if (_stopped || expectedConcurrencyToken == Guid.Empty || expectedConcurrencyToken != _token)
                throw ArtimationRecordingRules.Invalid();
            _stopped = true;
            _token = Guid.NewGuid();
            return Snapshot();
        }
    }
    public string StopAndCompile(ArtimationRecordingContext context, Guid expectedConcurrencyToken)
    {
        lock (_gate)
        {
            Validate(context);
            if (_stopped || expectedConcurrencyToken != _token || _actions.Count == 0)
                throw ArtimationRecordingRules.Invalid();
            var variables = new HashSet<string>(StringComparer.Ordinal);
            var nodes = new List<Dictionary<string, object>>
            {
                new() { ["id"] = "root", ["type"] = "sequence",
                    ["children"] = _actions.Select(action => action.Receipt.NodeId).ToArray() }
            };
            foreach (var (action, receipt) in _actions)
            {
                using var inputs = JsonDocument.Parse(action.InputsJson);
                var node = new Dictionary<string, object>
                {
                    ["id"] = receipt.NodeId, ["type"] = "action",
                    ["actionType"] = action.ActionType, ["actionVersion"] = action.ActionVersion
                };
                foreach (var property in inputs.RootElement.EnumerateObject())
                {
                    node.Add(property.Name, property.Value.Clone());
                    if (action.ActionType == "browser.fill" && property.Name == "value")
                        variables.Add(ArtimationRecordingRules.FillVariable(property.Value));
                }
                nodes.Add(node);
            }
            var graph = JsonSerializer.Serialize(new
            {
                graphVersion = ArtimationWorkflowSchemaVersions.Graph, entryNodeId = "root",
                variables = variables.OrderBy(name => name, StringComparer.Ordinal)
                    .Select(name => new { name, type = "string", required = true }),
                outputs = Array.Empty<object>(), nodes
            });
            var compiled = ArtimationWorkflowCompiler.CompileForPublication(ArtimationWorkflowSchemaVersions.Graph,
                graph, ArtimationRunnerTypes.Web, _context.ServiceType);
            _ = ArtimationSchedulingModel.Create(compiled.Plan);
            using var fingerprintDocument = JsonDocument.Parse(graph);
            _compiledFingerprint = ArtimationFingerprint.ComputeObject(fingerprintDocument.RootElement);
            _stopped = true;
            _token = Guid.NewGuid();
            return ArtimationFingerprint.CanonicalizeJson(graph);
        }
    }

    private void Validate(ArtimationRecordingContext context)
    {
        ArtimationRecordingRules.ValidateContext(context, _clock.GetUtcNow().UtcDateTime);
        if (ArtimationFingerprint.ComputeObject(context) != _contextFingerprint)
            throw ArtimationRecordingRules.Invalid();
    }
}
