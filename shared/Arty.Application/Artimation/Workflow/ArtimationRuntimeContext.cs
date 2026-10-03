using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Immutable scheduler inputs pinned with a typed-graph job. A context fingerprint
/// binds variables to the already-versioned scheduling contract and plan. It is
/// not a runner credential or authorization token.
/// </summary>
public sealed record ArtimationPinnedRuntimeContext(
    int SchedulingContractVersion,
    string SchedulingLimitsJson,
    string InitialVariablesJson,
    string ExecutionContractFingerprint,
    string RuntimeContextFingerprint);

public static class ArtimationRuntimeContextRules
{
    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    public static ArtimationPinnedRuntimeContext Pin(
        ArtimationExecutablePlan plan,
        string? initialVariablesJson = null,
        ArtimationSchedulingLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (
            !string.Equals(
                plan.CompatibilityMode,
                ArtimationWorkflowCompatibilityModes.TypedGraph,
                StringComparison.Ordinal))
        {
            throw new ArtimationValidationException(
                "artimation.schedule.runtime_context.legacy",
                "Only typed graph plans use the versioned scheduling runtime context.");
        }

        var selectedLimits =
            (limits ??
                new ArtimationSchedulingLimits())
            .Validate();

        var model =
            ArtimationSchedulingModel.Create(
                plan,
                selectedLimits);

        var variables =
            ArtimationInvocationRules.CanonicalObject(
                string.IsNullOrWhiteSpace(
                    initialVariablesJson)
                    ? "{}"
                    : initialVariablesJson,
                selectedLimits.MaximumPayloadBytes);

        _ =
            ArtimationSchedulingValues.Initial(
                plan,
                variables,
                selectedLimits.MaximumPayloadBytes);

        var limitsJson =
            ArtimationFingerprint.CanonicalizeJson(
                JsonSerializer.Serialize(
                    selectedLimits,
                    JsonOptions));

        var runtimeFingerprint =
            ArtimationInvocationRules.Hash(
                ArtimationFingerprint.CanonicalizeJson(
                    JsonSerializer.Serialize(
                        new
                        {
                            SchedulingContractVersion =
                                ArtimationSchedulingContract.Version,
                            PlanFingerprint =
                                plan.Fingerprint,
                            SchedulingLimitsJson =
                                limitsJson,
                            InitialVariablesJson =
                                variables,
                            ExecutionContractFingerprint =
                                model.Budget
                                    .ExecutionContractFingerprint
                        },
                        JsonOptions)));

        return new ArtimationPinnedRuntimeContext(
            SchedulingContractVersion:
                ArtimationSchedulingContract.Version,
            SchedulingLimitsJson:
                limitsJson,
            InitialVariablesJson:
                variables,
            ExecutionContractFingerprint:
                model.Budget
                    .ExecutionContractFingerprint,
            RuntimeContextFingerprint:
                runtimeFingerprint);
    }

    public static (
        ArtimationPinnedRuntimeContext Context,
        ArtimationSchedulingLimits Limits,
        ArtimationSchedulingModel Model)
        Restore(
            ArtimationExecutablePlan plan,
            int? schedulingContractVersion,
            string? schedulingLimitsJson,
            string? initialVariablesJson,
            string? executionContractFingerprint,
            string? runtimeContextFingerprint)
    {
        if (
            schedulingContractVersion !=
                ArtimationSchedulingContract.Version ||
            string.IsNullOrWhiteSpace(
                schedulingLimitsJson) ||
            string.IsNullOrWhiteSpace(
                initialVariablesJson) ||
            string.IsNullOrWhiteSpace(
                executionContractFingerprint) ||
            string.IsNullOrWhiteSpace(
                runtimeContextFingerprint))
        {
            throw new ArtimationValidationException(
                "artimation.schedule.runtime_context.required",
                "A complete pinned scheduling runtime context is required.");
        }

        ArtimationSchedulingLimits? limits;

        try
        {
            limits =
                JsonSerializer.Deserialize<
                    ArtimationSchedulingLimits>(
                        schedulingLimitsJson,
                        JsonOptions);
        }
        catch (JsonException)
        {
            throw new ArtimationValidationException(
                "artimation.schedule.runtime_context.invalid",
                "Pinned scheduling limits are invalid.");
        }

        if (limits is null)
        {
            throw new ArtimationValidationException(
                "artimation.schedule.runtime_context.invalid",
                "Pinned scheduling limits are required.");
        }

        ArtimationPinnedRuntimeContext expected;

        try
        {
            expected =
                Pin(
                    plan,
                    initialVariablesJson,
                    limits);
        }
        catch (
            Exception exception)
            when (
                exception is ArgumentException ||
                exception is InvalidOperationException)
        {
            throw new ArtimationValidationException(
                "artimation.schedule.runtime_context.invalid",
                "Pinned scheduling runtime context is invalid.");
        }

        if (
            !string.Equals(
                ArtimationFingerprint.CanonicalizeJson(
                    schedulingLimitsJson),
                expected.SchedulingLimitsJson,
                StringComparison.Ordinal) ||
            !string.Equals(
                executionContractFingerprint,
                expected.ExecutionContractFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                runtimeContextFingerprint,
                expected.RuntimeContextFingerprint,
                StringComparison.Ordinal))
        {
            throw new ArtimationValidationException(
                "artimation.schedule.runtime_context.mismatch",
                "Pinned scheduling runtime context fingerprint verification failed.");
        }

        return (
            expected,
            limits,
            ArtimationSchedulingModel.Create(
                plan,
                limits));
    }
}
