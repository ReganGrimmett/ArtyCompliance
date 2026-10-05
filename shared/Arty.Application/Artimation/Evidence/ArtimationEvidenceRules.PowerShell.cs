using System.Text.Json;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;

namespace Arty.Application.Artimation.Evidence;

public static partial class ArtimationEvidenceRules
{
    /// <summary>
    /// Converts only published execution results against their server-admitted
    /// request. The authenticated transport and current job/lease authority must
    /// still be checked by the caller before evidence materialization.
    /// </summary>
    public static IReadOnlyList<ArtimationEvidencePayload> FromPowerShellRunner(
        WindowsPowerShellExecutionResult result,
        WindowsPowerShellExecutionRequest expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        if(expected.AuthoringTest is not null)throw PowerShellEvidenceInvalid("authoring_purpose");
        return VerifiedPowerShellOutputs(result,expected);
    }

    public static IReadOnlyList<ArtimationEvidencePayload> FromAuthoringTestPowerShellRunner(
        WindowsPowerShellExecutionResult result,WindowsPowerShellExecutionRequest expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        if(expected.AuthoringTest is null)throw PowerShellEvidenceInvalid("authoring_purpose");
        return VerifiedPowerShellOutputs(result,expected);
    }

    private static IReadOnlyList<ArtimationEvidencePayload> VerifiedPowerShellOutputs(
        WindowsPowerShellExecutionResult result,WindowsPowerShellExecutionRequest expected)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(expected);
        _ = WindowsPowerShellRunnerRules.Validate(expected);

        if (!result.Succeeded || result.ErrorCode is not null)
            throw PowerShellEvidenceInvalid("result_failed");

        if (result.ExecutionId != expected.ExecutionId ||
            result.ActorOrganizationId != expected.ActorOrganizationId ||
            result.TargetOrganizationId != expected.TargetOrganizationId ||
            result.AssessmentId != expected.AssessmentId ||
            result.ArtimationDefinitionId != expected.ArtimationDefinitionId ||
            result.ArtimationVersionId != expected.ArtimationVersionId ||
            result.RunnerInstanceId != expected.RunnerInstanceId ||
            result.TargetMachineId != expected.TargetMachineId ||
            result.ConnectionId != expected.ConnectionId ||
            result.ConnectionVersionId != expected.ConnectionVersionId ||
            result.ConnectionFingerprint != expected.ConnectionFingerprint ||
            result.ScriptDefinitionId != expected.ScriptDefinitionId ||
            result.ScriptVersionId != expected.ScriptVersionId ||
            result.ScriptPublicationFingerprint != expected.ScriptPublicationFingerprint ||
            result.ScriptContentSha256 != expected.ScriptContentSha256 ||
            result.RuntimeEngine != expected.RuntimeEngine)
            throw PowerShellEvidenceInvalid("identity_mismatch");

        if (result.StartedAtUtc.Kind != DateTimeKind.Utc ||
            result.CompletedAtUtc.Kind != DateTimeKind.Utc ||
            result.StartedAtUtc == default ||
            result.CompletedAtUtc < result.StartedAtUtc)
            throw PowerShellEvidenceInvalid("time_invalid");

        if (result.Outputs is null || result.Outputs.Count != expected.Outputs.Count)
            throw PowerShellEvidenceInvalid("output_contract_invalid");

        var declarations = expected.Outputs.ToDictionary(x => x.Key, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var payloads = new List<ArtimationEvidencePayload>();
        long totalBytes = 0;

        foreach (var output in result.Outputs.OrderBy(x => x?.Key, StringComparer.Ordinal))
        {
            if (output is null || output.Key is null || !seen.Add(output.Key) ||
                !declarations.TryGetValue(output.Key, out var declaration) ||
                output.Kind != declaration.Kind ||
                output.FileName != WindowsPowerShellRunnerRules.OutputFileName(declaration) ||
                output.ContentType != (declaration.ContentType ?? "application/json") ||
                output.Content is null || output.Content.LongLength == 0 ||
                output.Content.LongLength > WindowsPowerShellRunnerRules.MaximumSingleOutputBytes)
                throw PowerShellEvidenceInvalid("output_contract_invalid");

            totalBytes += output.Content.LongLength;
            if (totalBytes > WindowsPowerShellRunnerRules.MaximumCapturedOutputBytes)
                throw PowerShellEvidenceInvalid("output_contract_invalid");

            // Copy before hashing so the resulting payload owns the verified bytes.
            var content = output.Content.ToArray();
            if (!string.Equals(Hash(content), output.Sha256Hex, StringComparison.Ordinal))
                throw PowerShellEvidenceInvalid("hash_mismatch");

            if (declaration.Kind != ArtimationScriptOutputKinds.File)
            {
                try
                {
                    using var typed = JsonDocument.Parse(content);
                    if (declaration.Kind == ArtimationScriptOutputKinds.Metadata &&
                        typed.RootElement.ValueKind != JsonValueKind.Object)
                        throw PowerShellEvidenceInvalid("typed_output_invalid");
                }
                catch (JsonException)
                {
                    throw PowerShellEvidenceInvalid("typed_output_invalid");
                }
            }

            payloads.Add(Payload(
                output.Key,
                declaration.Kind == ArtimationScriptOutputKinds.File
                    ? ArtimationEvidenceOutputKinds.CapturedFile
                    : ArtimationEvidenceOutputKinds.Structured,
                output.FileName, output.ContentType, content, declaration.IsPrimary,
                result.CompletedAtUtc,
                expected.AuthoringTest is { } test ? (object)new
                {
                    Source="RecipeAuthoringTestPowerShell",test.TestRunId,test.SnapshotId,test.DraftFingerprint,test.ScopeFingerprint,
                    expected.ExecutionId,expected.TargetOrganizationId,expected.RunnerInstanceId,expected.TargetMachineId,
                    expected.ConnectionId,expected.ConnectionVersionId,expected.ConnectionFingerprint,
                    expected.ScriptDefinitionId,expected.ScriptVersionId,expected.ScriptPublicationFingerprint,expected.ScriptContentSha256
                } : new
                {
                    Source = "PowerShellRunner",
                    expected.ExecutionId,
                    expected.ActorOrganizationId,
                    expected.TargetOrganizationId,
                    expected.AssessmentId,
                    expected.ArtimationDefinitionId,
                    expected.ArtimationVersionId,
                    expected.RunnerInstanceId,
                    expected.TargetMachineId,
                    expected.ConnectionId,
                    expected.ConnectionVersionId,
                    expected.ConnectionFingerprint,
                    expected.ScriptDefinitionId,
                    expected.ScriptVersionId,
                    expected.ScriptPublicationFingerprint,
                    expected.ScriptContentSha256,
                    expected.RuntimeEngine
                }));
        }

        ValidatePowerShellManifest(result.OutputManifestJson, payloads, declarations);
        _ = NormalizeOutputs(payloads.Select(x => x.Descriptor).ToArray());
        return payloads;
    }

    private static void ValidatePowerShellManifest(
        string json,
        IReadOnlyList<ArtimationEvidencePayload> payloads,
        IReadOnlyDictionary<string, ArtimationScriptOutputDefinition> declarations)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 65_536)
            throw PowerShellEvidenceInvalid("manifest_invalid");

        try
        {
            using var document = JsonDocument.Parse(json);
            RequirePowerShellFields(document.RootElement, ["outputs"]);
            var outputs = document.RootElement.GetProperty("outputs");
            if (outputs.ValueKind != JsonValueKind.Array || outputs.GetArrayLength() != payloads.Count)
                throw PowerShellEvidenceInvalid("manifest_invalid");
            var actual = payloads.ToDictionary(x => x.Descriptor.OutputKey, StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in outputs.EnumerateArray())
            {
                RequirePowerShellFields(entry, ["key", "kind", "fileName", "contentType", "bytes", "sha256"]);
                var key = entry.GetProperty("key").GetString();
                if (key is null || !seen.Add(key) || !actual.TryGetValue(key, out var payload))
                    throw PowerShellEvidenceInvalid("manifest_invalid");
                var descriptor = payload.Descriptor;
                if (entry.GetProperty("kind").GetString() != declarations[key].Kind ||
                    entry.GetProperty("fileName").GetString() != descriptor.FileName ||
                    entry.GetProperty("contentType").GetString() != descriptor.ContentType ||
                    !entry.GetProperty("bytes").TryGetInt64(out var bytes) || bytes != descriptor.FileSizeBytes ||
                    entry.GetProperty("sha256").GetString() != descriptor.Sha256Hex)
                    throw PowerShellEvidenceInvalid("manifest_invalid");
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            throw PowerShellEvidenceInvalid("manifest_invalid");
        }
    }

    private static void RequirePowerShellFields(JsonElement element, string[] fields)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw PowerShellEvidenceInvalid("manifest_invalid");
        var remaining = new HashSet<string>(fields, StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            if (!remaining.Remove(property.Name))
                throw PowerShellEvidenceInvalid("manifest_invalid");
        if (remaining.Count != 0)
            throw PowerShellEvidenceInvalid("manifest_invalid");
    }

    private static ArtimationEvidenceValidationException PowerShellEvidenceInvalid(string reason) =>
        Validation("artimation.evidence.powershell." + reason,
            "The published PowerShell result failed evidence validation.");
}
