using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Scripts;
using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

public static class ArtimationWorkflowSemanticValidator
{
    public static void ValidateAuthoredRecipe(
        int recipeSchemaVersion,
        string normalizedRecipeJson,
        string runnerType,
        string serviceType)
    {
        if (
            recipeSchemaVersion !=
                ArtimationWorkflowSchemaVersions.Graph)
        {
            return;
        }

        if (
            string.IsNullOrWhiteSpace(
                normalizedRecipeJson) ||
            !ArtimationRunnerTypes.All.Contains(
                runnerType))
        {
            return;
        }

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    normalizedRecipeJson);
        }
        catch (JsonException)
        {
            /*
             * The compatibility compiler owns structural JSON
             * diagnostics. CompileForPublication invokes it first.
             */
            return;
        }

        using (document)
        {
            var root =
                document.RootElement;

            if (
                root.ValueKind !=
                    JsonValueKind.Object ||
                !root.TryGetProperty(
                    "nodes",
                    out var nodes) ||
                nodes.ValueKind !=
                    JsonValueKind.Array)
            {
                return;
            }

            var outputKeys =
                new HashSet<string>(
                    StringComparer.Ordinal);

            foreach (var node in nodes.EnumerateArray())
            {
                if (
                    node.ValueKind !=
                        JsonValueKind.Object ||
                    !node.TryGetProperty(
                        "type",
                        out var nodeTypeElement) ||
                    nodeTypeElement.ValueKind !=
                        JsonValueKind.String ||
                    !string.Equals(
                        nodeTypeElement.GetString(),
                        ArtimationWorkflowNodeTypes.Action,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                ValidateAction(
                    node,
                    runnerType,
                    serviceType,
                    outputKeys);
            }
        }
    }

    private static void ValidateAction(
        JsonElement node,
        string runnerType,
        string serviceType,
        ISet<string> outputKeys)
    {
        var nodeId =
            node.TryGetProperty(
                "id",
                out var idElement) &&
            idElement.ValueKind ==
                JsonValueKind.String
                ? idElement.GetString() ??
                    "<unknown>"
                : "<unknown>";

        if (
            !node.TryGetProperty(
                "actionType",
                out var actionTypeElement) ||
            actionTypeElement.ValueKind !=
                JsonValueKind.String ||
            string.IsNullOrWhiteSpace(
                actionTypeElement.GetString()))
        {
            throw Validation(
                "artimation.workflow.action.type.required",
                $"Action node '{nodeId}' requires actionType.");
        }

        var actionType =
            actionTypeElement
                .GetString()!
                .Trim();

        if (actionType.Length > 128)
        {
            throw Validation(
                "artimation.workflow.action.type.limit",
                $"Action node '{nodeId}' actionType is too long.");
        }

        if (
            !node.TryGetProperty(
                "actionVersion",
                out var versionElement) ||
            versionElement.ValueKind !=
                JsonValueKind.Number ||
            !versionElement.TryGetInt32(
                out var actionVersion) ||
            actionVersion < 1)
        {
            throw Validation(
                "artimation.workflow.action.version.required",
                $"Action node '{nodeId}' requires a positive pinned actionVersion.");
        }

        if (
            !ArtimationWorkflowActionCatalog.TryGet(
                actionType,
                actionVersion,
                out var descriptor) ||
            descriptor is null)
        {
            throw Validation(
                "artimation.workflow.action.unsupported",
                $"Action '{actionType}' version {actionVersion} is not present in the server action catalog.");
        }

        if (
            !descriptor.SupportedRunnerTypes.Contains(
                runnerType,
                StringComparer.Ordinal))
        {
            throw Validation(
                "artimation.workflow.action.runner.unsupported",
                $"Action '{actionType}' version {actionVersion} is not supported by runner '{runnerType}'.");
        }

        if (
            !ArtimationWorkflowActionCatalog
                .IsServiceSupported(
                    descriptor,
                    serviceType))
        {
            throw Validation(
                "artimation.workflow.action.service.unsupported",
                $"Action '{actionType}' version {actionVersion} is not supported for service '{serviceType}'.");
        }

        if (!descriptor.IsAuthorable)
        {
            throw Validation(
                "artimation.workflow.action.system_managed",
                $"Action '{actionType}' is a locked system-managed workflow boundary.");
        }

        if (!descriptor.EnabledForPublication)
        {
            throw Validation(
                "artimation.workflow.action.unavailable",
                descriptor.AvailabilityReason ??
                    $"Action '{actionType}' is not available for publication.");
        }

        WebRunnerFrameRules.ValidatePublication(descriptor, node);
        WebRunnerBoundedCaptureRules.ValidatePublication(descriptor, node);
        ArtimationSemanticBrowserRules.ValidatePublication(descriptor, node);
        WebRunnerInteractionRules.ValidatePublicationChoices(actionType, node);
        WebRunnerDownloadRules.ValidatePublicationChoices(actionType, node);
        if (actionType == ArtimationConditionalAccessNavigationRules.ActionType &&
            actionVersion == ArtimationConditionalAccessNavigationRules.GuidedVersion)
            _ = ArtimationConditionalAccessNavigationRules.Parse(node);
        if (actionType == "script.powershell")
            _ = ArtimationPowerShellActionBindingRules.ParseWorkflowNode(node);
        foreach (var input in descriptor.Inputs)
        {
            if (
                !node.TryGetProperty(
                    input.Name,
                    out var value))
            {
                if (input.Required)
                {
                    throw Validation(
                        "artimation.workflow.action.input.required",
                        $"Action node '{nodeId}' requires input '{input.Name}'.");
                }

                continue;
            }

            if (
                value.ValueKind ==
                    JsonValueKind.Null)
            {
                if (input.Required)
                {
                    throw Validation(
                        "artimation.workflow.action.input.required",
                        $"Action node '{nodeId}' requires input '{input.Name}'.");
                }

                continue;
            }

            ValidateInput(
                nodeId,
                input,
                value);
        }

        if (
            node.TryGetProperty(
                "timeoutSeconds",
                out var timeoutElement))
        {
            if (
                timeoutElement.ValueKind !=
                    JsonValueKind.Number ||
                !timeoutElement.TryGetInt32(
                    out var timeoutSeconds) ||
                timeoutSeconds < 1 ||
                timeoutSeconds >
                    descriptor.MaximumTimeoutSeconds)
            {
                throw Validation(
                    "artimation.workflow.action.timeout.invalid",
                    $"Action node '{nodeId}' timeoutSeconds must be between 1 and {descriptor.MaximumTimeoutSeconds}.");
            }
        }

        if (
            node.TryGetProperty(
                "outputKey",
                out var outputKeyElement))
        {
            if (
                outputKeyElement.ValueKind !=
                    JsonValueKind.String ||
                string.IsNullOrWhiteSpace(
                    outputKeyElement.GetString()))
            {
                throw Validation(
                    "artimation.workflow.action.output_key.invalid",
                    $"Action node '{nodeId}' outputKey must be a non-empty string.");
            }

            var outputKey =
                outputKeyElement
                    .GetString()!
                    .Trim();

            if (outputKey.Length > 128)
            {
                throw Validation(
                    "artimation.workflow.action.output_key.limit",
                    $"Action node '{nodeId}' outputKey cannot exceed 128 characters.");
            }

            if (!outputKeys.Add(outputKey))
            {
                throw Validation(
                    "artimation.workflow.action.output_key.duplicate",
                    $"Workflow action output key '{outputKey}' is declared more than once.");
            }
        }
    }

    private static void ValidateInput(
        string nodeId,
        ArtimationWorkflowActionInputDescriptor input,
        JsonElement value)
    {
        /*
         * Governed references are not literal action-input
         * values. Recognize their complete representation
         * before applying the catalog literal-type schema.
         *
         * ArtimationSchedulingModel performs the second-stage
         * reference resolution against declared variables and
         * outputs after this publication catalog validation.
         */
        if (
            value.ValueKind ==
                JsonValueKind.Object)
        {
            if (
                value.TryGetProperty(
                    "$ref",
                    out var reference))
            {
                if (
                    value.EnumerateObject().Count() !=
                        1 ||
                    reference.ValueKind !=
                        JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(
                        reference.GetString()) ||
                    reference.GetString()!.Length >
                        512)
                {
                    throw Validation(
                        "artimation.workflow.action.reference.invalid",
                        $"Action node '{nodeId}' input '{input.Name}' contains an invalid typed reference.");
                }

                return;
            }

            if (
                !string.Equals(
                    input.ValueType,
                    ArtimationWorkflowActionValueTypes.Json,
                    StringComparison.Ordinal))
            {
                throw InputType(
                    nodeId,
                    input);
            }
        }

        if (
            value.ValueKind ==
                JsonValueKind.String)
        {
            var text =
                value.GetString() ??
                string.Empty;

            var containsOpen =
                text.Contains(
                    "{{",
                    StringComparison.Ordinal);

            var containsClose =
                text.Contains(
                    "}}",
                    StringComparison.Ordinal);

            if (containsOpen || containsClose)
            {
                if (
                    !containsOpen ||
                    !containsClose ||
                    !text.StartsWith(
                        "{{",
                        StringComparison.Ordinal) ||
                    !text.EndsWith(
                        "}}",
                        StringComparison.Ordinal) ||
                    text.Length < 5)
                {
                    throw Validation(
                        "artimation.workflow.action.reference.interpolation",
                        $"Action node '{nodeId}' input '{input.Name}' must use a whole-value typed reference.");
                }

                var referenceText =
                    text[2..^2]
                        .Trim();

                if (
                    string.IsNullOrWhiteSpace(
                        referenceText) ||
                    referenceText.Length >
                        512 ||
                    referenceText.Contains(
                        "{{",
                        StringComparison.Ordinal) ||
                    referenceText.Contains(
                        "}}",
                        StringComparison.Ordinal))
                {
                    throw Validation(
                        "artimation.workflow.action.reference.invalid",
                        $"Action node '{nodeId}' input '{input.Name}' contains an invalid typed reference.");
                }

                return;
            }
        }

        switch (input.ValueType)
        {
            case ArtimationWorkflowActionValueTypes.String:
            {
                if (
                    value.ValueKind !=
                        JsonValueKind.String)
                {
                    throw InputType(
                        nodeId,
                        input);
                }

                var text =
                    value.GetString() ??
                    string.Empty;

                if (
                    input.Required &&
                    string.IsNullOrWhiteSpace(
                        text))
                {
                    throw Validation(
                        "artimation.workflow.action.input.required",
                        $"Action node '{nodeId}' requires input '{input.Name}'.");
                }

                if (
                    input.MaximumLength.HasValue &&
                    text.Length >
                        input.MaximumLength.Value)
                {
                    throw Validation(
                        "artimation.workflow.action.input.limit",
                        $"Action node '{nodeId}' input '{input.Name}' exceeds its maximum length.");
                }

                if (
                    input.Options is { Count: > 0 } &&
                    !input.Options.Contains(text, StringComparer.Ordinal))
                {
                    throw Validation(
                        "artimation.workflow.action.input.option",
                        $"Action node '{nodeId}' input '{input.Name}' is not an allowed choice.");
                }

                break;
            }

            case ArtimationWorkflowActionValueTypes.Integer:
            {
                if (
                    value.ValueKind !=
                        JsonValueKind.Number ||
                    !value.TryGetInt32(
                        out var number))
                {
                    throw InputType(
                        nodeId,
                        input);
                }

                if (
                    input.MinimumInteger.HasValue &&
                    number <
                        input.MinimumInteger.Value)
                {
                    throw Validation(
                        "artimation.workflow.action.input.range",
                        $"Action node '{nodeId}' input '{input.Name}' is below its minimum.");
                }

                if (
                    input.MaximumInteger.HasValue &&
                    number >
                        input.MaximumInteger.Value)
                {
                    throw Validation(
                        "artimation.workflow.action.input.range",
                        $"Action node '{nodeId}' input '{input.Name}' exceeds its maximum.");
                }

                break;
            }

            case ArtimationWorkflowActionValueTypes.Boolean:
            {
                if (
                    value.ValueKind !=
                        JsonValueKind.True &&
                    value.ValueKind !=
                        JsonValueKind.False)
                {
                    throw InputType(
                        nodeId,
                        input);
                }

                break;
            }

            case ArtimationWorkflowActionValueTypes.Json:
            {
                break;
            }

            default:
            {
                throw Validation(
                    "artimation.workflow.action.schema.invalid",
                    $"Action node '{nodeId}' uses an unsupported input schema type.");
            }
        }
    }
    private static ArtimationValidationException InputType(
        string nodeId,
        ArtimationWorkflowActionInputDescriptor input)
    {
        return Validation(
            "artimation.workflow.action.input.type",
            $"Action node '{nodeId}' input '{input.Name}' must be '{input.ValueType}'.");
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
