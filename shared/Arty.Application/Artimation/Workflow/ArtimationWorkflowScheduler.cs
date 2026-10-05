using System.Globalization;
using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Deterministic replay-to-next-work evaluator over a pinned compiled plan and
/// durable action observations. This class performs no IO, reserves no lease,
/// does not persist receipts, and cannot authorize external work.
/// </summary>
public static class ArtimationWorkflowScheduler
{
    public static ArtimationScheduleDecision PlanNext(
        ArtimationSchedulingModel model,
        string initialVariablesJson,
        IReadOnlyList<ArtimationScheduleObservation> observations,
        DateTime executionStartedAtUtc,
        DateTime nowUtc, ArtimationRecipeAuthoringTestBinding? authoringTest=null) =>
        PlanNext(
            model,
            initialVariablesJson,
            observations,
            Array.Empty<ArtimationScheduleReviewContinuation>(),
            executionStartedAtUtc,
            nowUtc,authoringTest);

    public static ArtimationScheduleDecision PlanNext(
        ArtimationSchedulingModel model,
        string initialVariablesJson,
        IReadOnlyList<ArtimationScheduleObservation> observations,
        IReadOnlyList<ArtimationScheduleReviewContinuation> reviewContinuations,
        DateTime executionStartedAtUtc,
        DateTime nowUtc, ArtimationRecipeAuthoringTestBinding? authoringTest=null)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(observations);
        ArgumentNullException.ThrowIfNull(reviewContinuations);
        if (executionStartedAtUtc.Kind != DateTimeKind.Utc || nowUtc.Kind != DateTimeKind.Utc ||
            nowUtc < executionStartedAtUtc)
            throw Error("clock.invalid", "Scheduling requires ordered UTC execution timestamps.");
        if (observations.Count > model.Budget.MaximumActionInvocations)
            throw Error("history.limit", "Journal history exceeds the graph-specific invocation budget.");
        if (reviewContinuations.Count > model.Budget.MaximumNodeVisits)
            throw Error("review.history.limit", "Human-review history exceeds the graph-specific replay budget.");

        var context = new Evaluation(
            model, observations, reviewContinuations, executionStartedAtUtc, nowUtc,authoringTest);
        return context.Evaluate(initialVariablesJson);
    }

    private sealed class Evaluation
    {
        private readonly ArtimationSchedulingModel _model;
        private readonly ArtimationRecipeAuthoringTestBinding? _authoringTest;
        private readonly Dictionary<string, ArtimationScheduleObservation> _observations;
        private readonly HashSet<string> _used = new(StringComparer.Ordinal);
        private readonly List<ArtimationScheduledNode> _nodes = new();
        private readonly List<ArtimationScheduledReview> _reviews = new();
        private readonly Dictionary<string, ArtimationScheduleReviewContinuation> _continuations;
        private readonly HashSet<string> _usedContinuations = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _indices;
        private readonly DateTime _started;
        private readonly DateTime _now;
        private readonly DateTime _executionDeadline;
        private long _visits;

        internal Evaluation(
            ArtimationSchedulingModel model,
            IReadOnlyList<ArtimationScheduleObservation> observations,
            IReadOnlyList<ArtimationScheduleReviewContinuation> reviewContinuations,
            DateTime started,
            DateTime now,ArtimationRecipeAuthoringTestBinding? authoringTest)
        {
            _model = model; _started = started; _now = now; _authoringTest=authoringTest;
            _indices = model.Plan.Nodes.Select((node, index) => (node.Id, index))
                .ToDictionary(value => value.Id, value => value.index, StringComparer.Ordinal);
            _observations = new Dictionary<string, ArtimationScheduleObservation>(StringComparer.Ordinal);
            foreach (var observation in observations)
            {
                ArtimationInvocationRules.NormalizeFramePath(observation.FramePath);
                if (!_observations.TryAdd(observation.FramePath, observation))
                    throw Error("history.duplicate", "Journal contains duplicate scheduler frames.");
                if (observation.StartedAtUtc.Kind != DateTimeKind.Utc ||
                    observation.StartedAtUtc < started || observation.StartedAtUtc > now ||
                    (observation.CompletedAtUtc.HasValue &&
                        (observation.CompletedAtUtc.Value.Kind != DateTimeKind.Utc ||
                         observation.CompletedAtUtc < observation.StartedAtUtc ||
                         observation.CompletedAtUtc > now)))
                    throw Error("history.time", "Journal timestamps are inconsistent with the execution snapshot.");
            }

            _continuations = new Dictionary<string, ArtimationScheduleReviewContinuation>(StringComparer.Ordinal);
            DateTime? previousDecision = null;
            DateTime executionDeadline;
            try
            {
                executionDeadline = started.AddSeconds(model.Limits.MaximumExecutionSeconds);
            }
            catch (ArgumentOutOfRangeException)
            {
                throw Error("clock.invalid", "The configured execution deadline is outside supported UTC bounds.");
            }

            foreach (var continuation in reviewContinuations
                .OrderBy(value => value.RequestedAtUtc)
                .ThenBy(value => value.FramePath, StringComparer.Ordinal))
            {
                if (continuation.RequestId == Guid.Empty ||
                    string.IsNullOrWhiteSpace(continuation.NodeId) ||
                    continuation.NodeId != continuation.NodeId.Trim() ||
                    continuation.NodeId.Length > ArtimationHumanReviewRules.MaximumNodeIdLength ||
                    continuation.NodeId.Any(char.IsControl) ||
                    string.IsNullOrWhiteSpace(continuation.CauseFingerprint) ||
                    continuation.CauseFingerprint.Length != 64 ||
                    continuation.CauseFingerprint.Any(value => !Uri.IsHexDigit(value)) ||
                    continuation.CauseFingerprint != continuation.CauseFingerprint.ToLowerInvariant() ||
                    continuation.RequestedAtUtc.Kind != DateTimeKind.Utc ||
                    continuation.DecidedAtUtc.Kind != DateTimeKind.Utc ||
                    continuation.RequestedAtUtc.Ticks % 10 != 0 ||
                    continuation.DecidedAtUtc.Ticks % 10 != 0 ||
                    continuation.RequestedAtUtc < started ||
                    continuation.RequestedAtUtc >= executionDeadline ||
                    continuation.DecidedAtUtc < continuation.RequestedAtUtc ||
                    continuation.DecidedAtUtc > now ||
                    (previousDecision.HasValue && continuation.RequestedAtUtc < previousDecision.Value))
                    throw Error("review.history.invalid",
                        "Human-review continuation history is noncanonical or temporally inconsistent.");

                var canonicalFrame = ArtimationInvocationRules.NormalizeFramePath(continuation.FramePath);
                if (canonicalFrame != continuation.FramePath ||
                    !_continuations.TryAdd(continuation.FramePath, continuation))
                    throw Error("review.history.duplicate",
                        "Human-review continuation history contains a duplicate or noncanonical frame.");

                try
                {
                    executionDeadline = executionDeadline.Add(
                        continuation.DecidedAtUtc - continuation.RequestedAtUtc);
                }
                catch (ArgumentOutOfRangeException)
                {
                    throw Error("review.history.time",
                        "Human-review suspension history exceeds supported execution time bounds.");
                }
                previousDecision = continuation.DecidedAtUtc;
            }

            _executionDeadline = executionDeadline;
        }

        internal ArtimationScheduleDecision Evaluate(string variablesJson)
        {
            var scope = ArtimationSchedulingValues.Initial(_model.Plan, variablesJson, _model.Limits.MaximumPayloadBytes);
            if (_now >= _executionDeadline)
                return Decision(Result.Failed("execution.timeout"), "{}");

            var result = Node(_model.Plan.EntryNodeId, "r", scope, _started);
            if (_used.Count != _observations.Count)
                throw Error("history.unreachable",
                    "Journal includes action frames outside the decision path implied by earlier outcomes.");
            if (_usedContinuations.Count != _continuations.Count)
                throw Error("review.history.unreachable",
                    "Human-review continuation history includes a frame outside the replay decision path.");
            var outputs = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            if (result.State == ArtimationScheduleStates.Succeeded)
            {
                foreach (var output in _model.Plan.Outputs)
                {
                    var source = output.Source;
                    if (!source.StartsWith("outputs.", StringComparison.Ordinal) &&
                        !source.StartsWith("variables.", StringComparison.Ordinal))
                        source = "outputs." + source;
                    var value = scope.Resolve(source);
                    if (!ArtimationSchedulingValues.MatchesType(value, output.Type) &&
                        !(_authoringTest is null?ArtimationSchedulingValues.MatchesEvidenceReceipt(value, output.Type):ArtimationRecipeTestCaptureRules.Matches(value,output.Type,_authoringTest)))
                        throw Error("output.type", "Final output does not match its pinned workflow declaration.");
                    outputs.Add(output.Name, value);
                }
            }
            return Decision(result, ArtimationInvocationRules.CanonicalObject(
                JsonSerializer.Serialize(outputs), _model.Limits.MaximumPayloadBytes));
        }

        private ArtimationScheduleDecision Decision(Result result, string outputs)
        {
            // STEP241D5ED_REVIEW_DRAIN_BOUNDARY
            // ReviewRequired must never authorize releasing a runner while a
            // previously admitted external invocation is still running.
            var active = RunningActionCount();
            if (active > _model.Limits.MaximumConcurrency)
                throw Error("parallel.admission",
                    "Recorded active work exceeds the global concurrency boundary.");

            var reviews = result.State == ArtimationScheduleStates.ReviewRequired
                ? _reviews.OrderBy(value => value.FramePath, StringComparer.Ordinal).ToArray()
                : Array.Empty<ArtimationScheduledReview>();

            if (result.State == ArtimationScheduleStates.ReviewRequired)
            {
                if (reviews.Length == 0 ||
                    reviews.Select(value => value.FramePath).Distinct(StringComparer.Ordinal).Count() != reviews.Length)
                    throw Error("review.trigger.invalid",
                        "A review boundary requires unique server-derived leaf frames.");
                if (active > 0)
                    result = Result.Wait("review.draining", running: true);
            }

            return new ArtimationScheduleDecision(
                result.State, result.Actions.ToArray(), _nodes.ToArray(), outputs,
                result.Due, result.Reason, _model.Budget.ExecutionContractFingerprint)
            {
                Reviews = Array.AsReadOnly(reviews),
                ActiveInvocationCount = active
            };
        }

        private Result Node(string id, string path, ArtimationSchedulingValues scope,
            DateTime earliest, string? barrier = null, bool joinAuthorized = false)
        {
            if (id == barrier) return Result.Success(earliest);
            if (++_visits > _model.Limits.MaximumNodeVisits)
                throw Error("budget.exceeded", "Replay exhausted its node-visit budget.");
            var frame = ArtimationInvocationRules.NormalizeFramePath(path + "/n" + _indices[id].ToString(CultureInfo.InvariantCulture));
            var c = _model.Configuration[id];
            var type = Text(c, "type");
            var tracePosition = _nodes.Count;
            _nodes.Add(new ArtimationScheduledNode(id, frame, "Pending", null));
            var working = scope.Copy();
            Result result = type switch
            {
                "action" => Action(id, frame, c, working, earliest),
                "sequence" => Sequence(Ids(c, "children"), frame + "/s", working, earliest, barrier),
                "condition" => Node(
                    ArtimationBoundedExpression.Boolean(Expr(Text(c, "expression"), working))
                        ? Text(c, "trueNode") : Text(c, "falseNode"),
                    frame + "/c", working, earliest, barrier),
                "switch" => Switch(c, frame, working, earliest, barrier),
                "validation" => ArtimationSchedulingValidation.Accept(c, working)
                    ? Result.Success(earliest) : Result.Failed("validation.rejected", earliest),
                "retry" => Retry(c, frame, working, earliest, barrier),
                "attempt-group" => Alternatives(Ids(c, "attempts"), c, frame, working, earliest, barrier),
                "fallback" => Alternatives(new[] { Text(c, "primaryNode") }.Concat(Ids(c, "fallbackNodes")).ToArray(),
                    c, frame, working, earliest, barrier),
                "for-each" => ForEach(c, frame, working, earliest, barrier),
                "repeat-until" => Repeat(c, frame, working, earliest, barrier),
                "parallel" => Parallel(c, frame, working, earliest, barrier),
                "join" when joinAuthorized => Result.Success(earliest),
                "join" => throw Error("join.scope", "Join was reached outside its owning parallel group."),
                _ => throw Error("node.unsupported", "Node type is not supported by this scheduling contract.")
            };
            if (result.State == ArtimationScheduleStates.Failed)
            {
                var behavior = Text(c, "failureBehavior", "Stop");
                if (behavior == "Continue")
                {
                    // Failed method outputs are never made available as successful results.
                    working = scope.Copy();
                    result = Result.Success(result.Completed ?? earliest) with { Reason = "continued.with_warning" };
                }
                else if (behavior == "Fallback")
                {
                    working = scope.Copy();
                    result = Node(Text(c, "failureNodeId"), frame + "/f", working,
                        result.Completed ?? earliest, barrier);
                }
            }
            if (result.State == ArtimationScheduleStates.Succeeded)
            {
                scope.Merge(working);
                var next = Ids(c, "next");
                if (next.Length > 0)
                {
                    var nextResult = Sequence(next, frame + "/next", scope, result.Completed ?? earliest, barrier);
                    if (nextResult.Reason is null && result.Reason is not null)
                        nextResult = nextResult with { Reason = result.Reason };
                    result = nextResult;
                }
            }
            _nodes[tracePosition] = new ArtimationScheduledNode(id, frame, result.State, result.Reason);
            return result;
        }

        private Result Sequence(string[] children, string path, ArtimationSchedulingValues scope,
            DateTime earliest, string? barrier)
        {
            var completed = earliest;
            string? warning = null;
            for (var i = 0; i < children.Length; i++)
            {
                var result = Node(children[i], path + i.ToString(CultureInfo.InvariantCulture), scope, completed, barrier);
                if (result.State != ArtimationScheduleStates.Succeeded) return result;
                completed = result.Completed ?? completed;
                warning ??= result.Reason;
            }
            return Result.Success(completed) with { Reason = warning };
        }

        private Result Action(string id, string frame, JsonElement c, ArtimationSchedulingValues scope, DateTime earliest)
        {
            var descriptor = _model.Actions[id];
            var inputs = ArtimationSchedulingValues.InputJson(c, descriptor, scope, _model.Limits.MaximumPayloadBytes);
            var inputHash = ArtimationInvocationRules.Hash(inputs);
            var timeout = c.TryGetProperty("timeoutSeconds", out var time)
                ? time.GetInt32() : Math.Min(descriptor.MaximumTimeoutSeconds, _model.Limits.MaximumExecutionSeconds);
            if (!_observations.TryGetValue(frame, out var observation))
            {
                if (_now < earliest) return Result.Wait("retry.delay", earliest);
                return Result.Ready(new ArtimationScheduledAction(id, frame, descriptor.ActionType,
                    descriptor.Version, inputs, inputHash, timeout,
                    new[] { _now.AddSeconds(timeout), _executionDeadline }.Min()));
            }
            _used.Add(frame);
            if (observation.NodeId != id || observation.ActionType != descriptor.ActionType ||
                observation.ActionVersion != descriptor.Version || observation.InputFingerprint != inputHash ||
                observation.StartedAtUtc < earliest)
                throw Error("history.identity", "Recorded action identity, bound inputs, or admission time do not match the schedule.");
            if (observation.State == ArtimationInvocationStates.Running)
            {
                if (observation.CompletedAtUtc.HasValue || observation.OutputsJson is not null ||
                    observation.OutcomeFingerprint is not null)
                    throw Error("history.state", "A running action cannot contain a committed outcome.");
                return Result.Wait("action.in_progress", running: true);
            }
            if (observation.State == ArtimationInvocationStates.InDoubt)
            {
                if (!observation.CompletedAtUtc.HasValue || observation.OutputsJson is not null ||
                    observation.OutcomeFingerprint is not null)
                    throw Error("history.state", "An uncertain action must have a terminal timestamp and no successful output.");
                return new Result(ArtimationScheduleStates.InDoubt, "outcome.unknown", observation.CompletedAtUtc, null,
                    Array.Empty<ArtimationScheduledAction>(), false);
            }
            if (observation.State is not (ArtimationInvocationStates.Succeeded or ArtimationInvocationStates.Failed) ||
                !observation.CompletedAtUtc.HasValue || observation.OutputsJson is null)
                throw Error("history.state", "The action outcome is incomplete or invalid.");
            var canonical = ArtimationInvocationRules.CanonicalObject(observation.OutputsJson, _model.Limits.MaximumPayloadBytes);
            var succeeded = observation.State == ArtimationInvocationStates.Succeeded;
            if (ArtimationInvocationRules.OutcomeFingerprint(succeeded, canonical,
                observation.FailureCode, observation.FailureMessage) != observation.OutcomeFingerprint)
                throw Error("history.fingerprint", "Recorded outcome fingerprint verification failed.");
            if (!succeeded)
            {
                if (canonical != "{}") throw Error("history.state", "A failed action cannot publish successful outputs.");
                return Result.Failed("action.failed", observation.CompletedAtUtc);
            }
            if (observation.FailureCode is not null || observation.FailureMessage is not null)
                throw Error("history.state", "A successful action cannot contain failure metadata.");
            using var document = JsonDocument.Parse(canonical);
            var outputs = document.RootElement;
            if (outputs.EnumerateObject().Any(value => !descriptor.Outputs.Any(output => output.Name == value.Name)))
                throw Error("history.output", "Action outcome contains an undeclared output.");
            foreach (var output in descriptor.Outputs)
            {
                if (!outputs.TryGetProperty(output.Name, out var value) || value.ValueKind == JsonValueKind.Null)
                {
                    if (output.Required) throw Error("history.output", "Required action output is missing.");
                }
                else if (!ArtimationSchedulingValues.MatchesType(value, output.ValueType) &&
                    !(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter(descriptor.ActionType, descriptor.Version) &&
                      (_authoringTest is null?ArtimationSchedulingValues.MatchesEvidenceReceipt(value, output.ValueType, inputs):ArtimationRecipeTestCaptureRules.Matches(value,output.ValueType,_authoringTest,inputs))))
                    throw Error("history.output", "Recorded output violates its action schema.");
            }
            scope.Set("outputs." + id, outputs);
            scope.Set("outputs.last", outputs);
            if (c.TryGetProperty("outputKey", out var key))
            {
                if (descriptor.Outputs.Count != 1)
                    throw Error("output.alias", "An outputKey alias requires exactly one declared action output.");
                scope.Set("outputs." + key.GetString(), outputs.GetProperty(descriptor.Outputs[0].Name));
            }
            return Result.Success(observation.CompletedAtUtc.Value);
        }

        private Result Switch(JsonElement c, string frame, ArtimationSchedulingValues scope,
            DateTime earliest, string? barrier)
        {
            var value = Expr(Text(c, "expression"), scope);
            var key = value.ValueKind switch
            {
                JsonValueKind.String => value.GetString()!,
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null => value.GetRawText(),
                _ => throw Error("switch.value", "Switch requires a bounded scalar value.")
            };
            if (c.GetProperty("cases").TryGetProperty(key, out var target))
                return Node(target.GetString()!, frame + "/case", scope, earliest, barrier);
            if (c.TryGetProperty("defaultNode", out target))
                return Node(target.GetString()!, frame + "/default", scope, earliest, barrier);
            return Result.Failed("switch.no_match", earliest);
        }

        private Result Retry(JsonElement c, string frame, ArtimationSchedulingValues scope,
            DateTime earliest, string? barrier)
        {
            var count = Int(c, "maxAttempts");
            var due = earliest;
            for (var i = 0; i < count; i++)
            {
                var attemptScope = scope.Copy();
                var attempt = Node(Text(c, "targetNode"), frame + "/try" + i.ToString(CultureInfo.InvariantCulture),
                    attemptScope, due, barrier);
                if (attempt.State == ArtimationScheduleStates.Succeeded)
                { scope.Merge(attemptScope); return attempt; }
                if (attempt.State != ArtimationScheduleStates.Failed) return attempt;
                if (i == count - 1) return Result.Failed("retry.exhausted", attempt.Completed ?? due);
                due = (attempt.Completed ?? due).AddSeconds(Int(c, "baseDelaySeconds"));
                if (_now < due) return Result.Wait("retry.delay", due);
            }
            throw Error("retry.invalid", "Retry attempts must be bounded.");
        }

        private Result Alternatives(string[] alternatives, JsonElement c, string frame,
            ArtimationSchedulingValues scope, DateTime earliest, string? barrier)
        {
            var completed = earliest;
            for (var i = 0; i < alternatives.Length; i++)
            {
                var candidate = scope.Copy();
                candidate.ClearLast();
                var result = Node(alternatives[i], frame + "/method" + i.ToString(CultureInfo.InvariantCulture),
                    candidate, completed, barrier);
                if (result.State is not (ArtimationScheduleStates.Succeeded or ArtimationScheduleStates.Failed))
                    return result;
                completed = result.Completed ?? completed;
                if (result.State == ArtimationScheduleStates.Succeeded &&
                    ArtimationSchedulingValidation.Accept(c.GetProperty("accept"), candidate))
                {
                    scope.Merge(candidate);
                    scope.Set("outputs." + Text(c, "id") + ".method", JsonSerializer.SerializeToElement(alternatives[i]));
                    if (c.TryGetProperty("outputMap", out var map))
                    {
                        foreach (var output in map.EnumerateObject())
                            scope.Set("outputs." + output.Name, Expr(output.Value.GetString()!, candidate));
                    }
                    return Result.Success(completed);
                }
            }
            if (Text(c, "onExhausted", "Stop") != "ManualReview")
                return Result.Failed("acceptance.exhausted", completed);

            var review = ArtimationScheduledReviewFactory.Create(
                _model.Budget.ExecutionContractFingerprint, Text(c, "id"), frame,
                _observations.Values);

            if (_continuations.TryGetValue(frame, out var continuation))
            {
                if (!_usedContinuations.Add(frame) ||
                    continuation.NodeId != review.NodeId ||
                    continuation.CauseFingerprint != review.CauseFingerprint ||
                    continuation.RequestedAtUtc < completed)
                    throw Error("review.history.mismatch",
                        "A human-review continuation does not match the exact exhausted scheduler trigger.");

                // Continue is permission to resume control flow only. No failed
                // candidate output, method provenance, or normalized evidence is
                // promoted into the successful output scope.
                return Result.Success(completed) with
                {
                    Reason = "acceptance.review_continued"
                };
            }

            _reviews.Add(review);

            return new Result(
                ArtimationScheduleStates.ReviewRequired, "acceptance.review_required",
                completed, null, Array.Empty<ArtimationScheduledAction>(), false);
        }

        private Result ForEach(JsonElement c, string frame, ArtimationSchedulingValues scope,
            DateTime earliest, string? barrier)
        {
            var items = Expr(Text(c, "source"), scope);
            if (items.ValueKind != JsonValueKind.Array || items.GetArrayLength() > Int(c, "maxItems"))
                throw Error("loop.items", "For Each requires an array within its declared maximum item count.");
            var completed = earliest;
            var index = 0;
            foreach (var item in items.EnumerateArray())
            {
                var local = scope.Copy();
                local.Set("locals." + Text(c, "itemVariable"), item);
                local.Set("locals.index", JsonSerializer.SerializeToElement(index));
                var result = Node(Text(c, "bodyNode"), frame + "/item" + index.ToString(CultureInfo.InvariantCulture),
                    local, completed, barrier);
                if (result.State != ArtimationScheduleStates.Succeeded) return result;
                scope.Merge(local);
                completed = result.Completed ?? completed;
                index++;
            }
            return Result.Success(completed);
        }

        private Result Repeat(JsonElement c, string frame, ArtimationSchedulingValues scope,
            DateTime earliest, string? barrier)
        {
            var completed = earliest;
            var deadline = LocalDeadline(
                earliest, Int(c, "timeoutSeconds"), frame);
            for (var i = 0; i < Int(c, "maxIterations"); i++)
            {
                // Completed historical iterations can replay after the deadline;
                // no additional action is admitted after the loop timeout.
                var iteration = scope.Copy();
                iteration.Set("locals.iteration", JsonSerializer.SerializeToElement(i));
                var result = Node(Text(c, "bodyNode"), frame + "/iteration" + i.ToString(CultureInfo.InvariantCulture),
                    iteration, completed, barrier);
                if (result.State != ArtimationScheduleStates.Succeeded)
                {
                    if (_now >= deadline)
                        return Result.Failed("loop.timeout", completed) with { Running = result.Running };
                    return result with
                    {
                        Actions = result.Actions.Select(action => action with
                        {
                            NotAfterUtc = action.NotAfterUtc > deadline ? deadline : action.NotAfterUtc
                        }).ToArray()
                    };
                }
                completed = result.Completed ?? completed;
                if (completed > deadline) return Result.Failed("loop.timeout", completed);
                scope.Merge(iteration);
                if (ArtimationBoundedExpression.Boolean(Expr(Text(c, "condition"), scope)))
                    return Result.Success(completed);
                if (_now >= deadline) return Result.Failed("loop.timeout", completed);
            }
            return Result.Failed("loop.exhausted", completed);
        }

        private Result Parallel(JsonElement c, string frame, ArtimationSchedulingValues scope,
            DateTime earliest, string? outerBarrier)
        {
            var branches = Ids(c, "branches");
            var join = Text(c, "joinNode");
            var degree = Int(c, "maxDegreeOfParallelism");
            var results = new List<(Result Result, ArtimationSchedulingValues Scope, int Index)>();
            for (var i = 0; i < branches.Length; i++)
            {
                var local = scope.Copy();
                var result = Node(branches[i], frame + "/branch" + i.ToString(CultureInfo.InvariantCulture),
                    local, earliest, join);
                results.Add((result, local, i));
            }
            var active = results.Count(value => value.Result.Running);
            if (active > degree || RunningActionCount() > _model.Limits.MaximumConcurrency)
                throw Error("parallel.admission", "Recorded active work exceeds the declared concurrency boundary.");
            if (results.Any(value => value.Result.State == ArtimationScheduleStates.InDoubt))
                return new Result(ArtimationScheduleStates.InDoubt, "parallel.outcome_unknown", null, null,
                    Array.Empty<ArtimationScheduledAction>(), results.Any(value => value.Result.Running));
            if (results.Any(value => value.Result.State == ArtimationScheduleStates.ReviewRequired))
                return new Result(ArtimationScheduleStates.ReviewRequired, "parallel.review_required", null, null,
                    Array.Empty<ArtimationScheduledAction>(), results.Any(value => value.Result.Running));

            var successes = results.Where(value => value.Result.State == ArtimationScheduleStates.Succeeded).ToArray();
            var failures = results.Where(value => value.Result.State == ArtimationScheduleStates.Failed).ToArray();
            var any = Text(_model.Configuration[join], "mode") == "Any";
            var joinSatisfied = any ? successes.Length > 0 : successes.Length == branches.Length;
            var joinFailed = any ? failures.Length == branches.Length : failures.Length > 0;

            if (joinSatisfied || joinFailed)
            {
                // Any does not claim success while another external call is still in flight.
                // The host must drain/cancel outstanding branches through the journal.
                if (active > 0) return Result.Wait("join.draining", running: true);
                if (joinFailed) return Result.Failed("join.failed",
                    results.Select(value => value.Result.Completed ?? earliest).Max());
                DateTime completed;
                if (any)
                {
                    var winner = successes.OrderBy(value => value.Result.Completed).ThenBy(value => value.Index).First();
                    scope.Merge(winner.Scope);
                    scope.Set("outputs." + Text(c, "id") + ".branch", JsonSerializer.SerializeToElement(branches[winner.Index]));
                    completed = results.Select(value => value.Result.Completed ?? earliest).Max();
                }
                else
                {
                    scope.MergeParallel(successes.Select(value => value.Scope));
                    scope.Set("outputs.last", JsonSerializer.SerializeToElement(new
                    {
                        branches = successes.Select(value => branches[value.Index]).ToArray()
                    }));
                    completed = successes.Max(value => value.Result.Completed ?? earliest);
                }
                return Node(join, frame + "/join", scope, completed, outerBarrier, joinAuthorized: true);
            }

            var slots = Math.Max(0, degree - active);
            var work = new List<ArtimationScheduledAction>();
            // Continue already-active nested branches without taking another top-level slot.
            foreach (var value in results.Where(value => value.Result.Running))
                work.AddRange(value.Result.Actions);
            foreach (var value in results.Where(value => !value.Result.Running && value.Result.Actions.Count > 0))
            {
                if (slots == 0) break;
                slots--;
                work.AddRange(value.Result.Actions);
            }
            // Global cap is an extra ceiling across nested groups.
            work = work.Take(Math.Max(0, _model.Limits.MaximumConcurrency - RunningActionCount())).ToList();
            if (work.Count > 0) return new Result(ArtimationScheduleStates.Ready, null, null, null, work, active > 0);
            var dueDates = results.Where(value => value.Result.Due.HasValue).Select(value => value.Result.Due!.Value).ToArray();
            return Result.Wait("parallel.waiting", dueDates.Length > 0 ? dueDates.Min() : null, active > 0);
        }

        private DateTime LocalDeadline(DateTime origin, int seconds, string frame)
        {
            long suspendedTicks = 0;
            var prefix = frame + "/";
            foreach (var continuation in _continuations.Values)
            {
                if (continuation.FramePath.StartsWith(prefix, StringComparison.Ordinal))
                    suspendedTicks = checked(
                        suspendedTicks +
                        (continuation.DecidedAtUtc - continuation.RequestedAtUtc).Ticks);
            }

            try
            {
                return origin.AddSeconds(seconds).AddTicks(suspendedTicks);
            }
            catch (ArgumentOutOfRangeException)
            {
                throw Error("review.history.time",
                    "Human-review suspension history exceeds a bounded loop timeout.");
            }
        }

        private int RunningActionCount() => _observations.Values.Count(value => value.State == ArtimationInvocationStates.Running);
        private static JsonElement Expr(string source, ArtimationSchedulingValues values)
        {
            if (source.StartsWith("{{", StringComparison.Ordinal) && source.EndsWith("}}", StringComparison.Ordinal))
                source = source[2..^2].Trim();
            return ArtimationBoundedExpression.Evaluate(source, values.Resolve);
        }
    }

    private sealed record Result(
        string State, string? Reason, DateTime? Completed, DateTime? Due,
        IReadOnlyList<ArtimationScheduledAction> Actions, bool Running)
    {
        internal static Result Success(DateTime completed) =>
            new(ArtimationScheduleStates.Succeeded, null, completed, null, Array.Empty<ArtimationScheduledAction>(), false);
        internal static Result Failed(string reason, DateTime? completed = null) =>
            new(ArtimationScheduleStates.Failed, reason, completed, null, Array.Empty<ArtimationScheduledAction>(), false);
        internal static Result Wait(string reason, DateTime? due = null, bool running = false) =>
            new(ArtimationScheduleStates.Waiting, reason, null, due, Array.Empty<ArtimationScheduledAction>(), running);
        internal static Result Ready(ArtimationScheduledAction action) =>
            new(ArtimationScheduleStates.Ready, null, null, null, new[] { action }, false);
    }

    private static string Text(JsonElement c, string key, string? fallback = null) =>
        ArtimationSchedulingModel.Text(c, key, fallback);
    private static int Int(JsonElement c, string key) => ArtimationSchedulingModel.Int(c, key);
    private static string[] Ids(JsonElement c, string key) => ArtimationSchedulingModel.Ids(c, key);
    private static ArtimationValidationException Error(string suffix, string message) =>
        ArtimationSchedulingErrors.Invalid(suffix, message);
}