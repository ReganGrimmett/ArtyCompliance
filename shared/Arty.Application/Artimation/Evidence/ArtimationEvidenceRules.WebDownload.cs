using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Artimation.Evidence;

public static partial class ArtimationEvidenceRules
{
    public static ArtimationEvidencePayload FromWebRunnerDownload(
        WebRunnerDownloadCapture capture, ArtimationNativeActionRequest expected)
    {
        if(expected.AuthoringTest is not null)throw DownloadEvidenceInvalid();
        return VerifiedWebDownload(capture,expected);
    }

    /// <summary>Verified private test bytes; no Artifact or Assessment evidence authority is conferred.</summary>
    public static ArtimationEvidencePayload FromAuthoringTestWebRunnerDownload(
        WebRunnerDownloadCapture capture,ArtimationNativeActionRequest expected)
    {
        if(expected.AuthoringTest is null)throw DownloadEvidenceInvalid();
        return VerifiedWebDownload(capture,expected);
    }

    private static ArtimationEvidencePayload VerifiedWebDownload(WebRunnerDownloadCapture capture,ArtimationNativeActionRequest expected)
    {
        var binding = expected.WebDownload ?? throw DownloadEvidenceInvalid();
        WebRunnerDownloadRules.ValidateBinding(binding, expected);
        var file = capture.File;
        if (capture.Binding.BindingFingerprint != binding.BindingFingerprint ||
            capture.Binding.BindingFingerprint != WebRunnerDownloadRules.ComputeBindingFingerprint(capture.Binding) ||
            capture.ObservedAtUtc.Kind != DateTimeKind.Utc || capture.ObservedAtUtc < binding.AdmittedAtUtc ||
            capture.ObservedAtUtc > binding.NotAfterUtc ||
            capture.ObservedAtUtc > DateTime.UtcNow.AddSeconds(5) || file is null ||
            file.FileName != binding.Declaration.FileName || file.ContentType != binding.Declaration.ContentType ||
            file.Content is null || file.Content.Length is < 1 || file.Content.Length > binding.Declaration.MaximumBytes)
            throw DownloadEvidenceInvalid();
        var content = file.Content.ToArray();
        if (Hash(content) != file.Sha256Hex) throw DownloadEvidenceInvalid();
        var payload = Payload("web.download." + binding.InvocationId.ToString("N"),
            ArtimationEvidenceOutputKinds.CapturedFile, file.FileName, file.ContentType,
            content, true, capture.ObservedAtUtc, expected.AuthoringTest is { } test ? (object)new
            {
                Source="RecipeAuthoringTestDownload",test.TestRunId,test.SnapshotId,test.DraftFingerprint,test.ScopeFingerprint,
                binding.InvocationId,binding.ExecutionId,binding.AttemptId,binding.RunnerInstanceId,binding.TargetOrganizationId,
                binding.ConnectionId,binding.ConnectionVersionId,binding.ConnectionFingerprint,binding.PolicyFingerprint,binding.BindingFingerprint
            } : new
            {
                Source = "WebRunnerDownload", binding.InvocationId, binding.ExecutionId,
                binding.AttemptId, binding.RunnerInstanceId, binding.ActorOrganizationId,
                binding.TargetOrganizationId, binding.AssessmentId, binding.ArtimationDefinitionId,
                binding.ArtimationVersionId, binding.ArtifactDefinitionId, binding.ArtifactDefinitionVersionId,
                binding.ConnectionId, binding.ConnectionVersionId, binding.ConnectionFingerprint,
                binding.PolicyFingerprint, binding.BindingFingerprint
            });
        _ = NormalizeOutputs([payload.Descriptor]);
        return payload;
    }

    private static ArtimationEvidenceValidationException DownloadEvidenceInvalid() =>
        Validation("artimation.evidence.web_download.invalid", "The admitted download result failed evidence validation.");
}