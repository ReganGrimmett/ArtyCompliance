using System.Text.Json;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Artimation.Recording;

public sealed record ArtimationRecipeReferenceImage(
    string NodeId, Guid ImageVersionId, string Sha256, string Fingerprint);

public static class ArtimationRecipeReferenceImageRules
{
    public static IReadOnlyList<ArtimationRecipeReferenceImage> Parse(string recipeJson, ArtimationExecutablePlan plan)
    {
        using var document = JsonDocument.Parse(recipeJson);
        var root = document.RootElement;
        if (!root.TryGetProperty("referenceImages", out var references)) return [];
        if (root.EnumerateObject().Count(value => value.Name == "referenceImages") != 1 ||
            plan.SourceRecipeSchemaVersion != ArtimationWorkflowSchemaVersions.Graph ||
            references.ValueKind != JsonValueKind.Array || references.GetArrayLength() > ArtimationRecordingRules.MaximumActions)
            throw Invalid();
        var result = new List<ArtimationRecipeReferenceImage>();
        var nodeIds = new HashSet<string>(StringComparer.Ordinal);
        var imageIds = new HashSet<Guid>();
        foreach (var reference in references.EnumerateArray())
        {
            if (reference.ValueKind != JsonValueKind.Object || reference.EnumerateObject().Count() != 4 ||
                reference.EnumerateObject().Any(value => value.Name is not ("nodeId" or "imageVersionId" or "sha256" or "fingerprint")) ||
                !reference.TryGetProperty("nodeId", out var node) || node.ValueKind != JsonValueKind.String ||
                !reference.TryGetProperty("imageVersionId", out var id) || id.ValueKind != JsonValueKind.String ||
                !id.TryGetGuid(out var imageId) || imageId == Guid.Empty ||
                !reference.TryGetProperty("sha256", out var sha) || sha.ValueKind != JsonValueKind.String ||
                !reference.TryGetProperty("fingerprint", out var fingerprint) || fingerprint.ValueKind != JsonValueKind.String ||
                !ArtimationGovernanceRules.IsSha256(sha.GetString()) ||
                !ArtimationGovernanceRules.IsSha256(fingerprint.GetString()) ||
                !nodeIds.Add(node.GetString()!) || !imageIds.Add(imageId))
                throw Invalid();
            var target = plan.Nodes.SingleOrDefault(value => value.Id == node.GetString());
            if (target is null || target.Type != ArtimationWorkflowNodeTypes.Action || plan.RunnerType != ArtimationRunnerTypes.Web)
                throw Invalid();
            using var configuration = JsonDocument.Parse(target.ConfigurationJson);
            if (!configuration.RootElement.TryGetProperty("actionType", out var action) ||
                action.ValueKind != JsonValueKind.String || !action.GetString()!.StartsWith("browser.", StringComparison.Ordinal))
                throw Invalid();
            result.Add(new(node.GetString()!, imageId, sha.GetString()!, fingerprint.GetString()!));
        }
        return result;
    }
    private static ArtimationValidationException Invalid() =>
        new("artimation.reference_image.reference_invalid", "Reference images require bounded exact versions on existing browser action nodes.");
}