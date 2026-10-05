using System.Text.Json;
using Arty.Application.Artimation.Workflow;
namespace Arty.Application.Artimation.Web;
public static class WebRunnerFrameRules
{
    public static void ValidatePublication(ArtimationWorkflowActionDescriptor descriptor, JsonElement inputs)
    {
        if (!inputs.TryGetProperty("frameSelector", out var value)) return;
        if (!descriptor.Inputs.Any(input => input.Name == "frameSelector") ||
            value.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(value.GetString()))
            throw new ArtimationValidationException("artimation.workflow.browser.frame_invalid",
                "Frame targeting requires a nonempty selector on a supported action version.");
        // Existing typed input validation resolves references, types and length limits.
    }
}