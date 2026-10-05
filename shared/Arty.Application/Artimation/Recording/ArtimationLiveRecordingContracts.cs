using System.Text.Json;
using System.Text.Json.Serialization;
namespace Arty.Application.Artimation.Recording;

/// <summary>Manual authoring only; no production Job, Version, execution or evidence authority.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationLiveRecordingClaimRequest(Guid RequestId, int ProtocolVersion,
    string ApplicationVersion, string BuildSha256, Guid TargetMachineId);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationLiveRecordingEnvelope(Guid LeaseToken, int ProtocolVersion,
    string ApplicationVersion, string BuildSha256);
public sealed record ArtimationLiveRecordingLease(Guid RequestId, Guid AttemptId, Guid RunnerInstanceId,
    Guid TargetMachineId, Guid LeaseToken, ArtimationRecordingContext Context, string ClaimFingerprint, bool IsReplay);
public sealed record ArtimationLiveRecordingCommand(Guid CommandId, Guid ExpectedRecordingConcurrencyToken,
    ArtimationRecordedAction Action, string VariablesJson);
public sealed record ArtimationLiveRecordingDelivery(ArtimationLiveRecordingLease Lease,
    ArtimationLiveRecordingCommand? Command);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationLiveRecordingQueueRequest(Guid ExpectedConcurrencyToken,
    ArtimationRecordedAction Action, string VariablesJson = "{}");
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationLiveRecordingObservation(ArtimationLiveRecordingEnvelope Envelope,
    bool Succeeded, string? FrameBase64 = null);
public sealed record ArtimationLiveRecordingCommandState(Guid CommandId, string State,
    ArtimationRecordedAction Action, Guid RecordingConcurrencyToken, string? FrameBase64 = null, Guid SessionId = default);
public static class ArtimationLiveRecordingRules
{
    public const string Purpose = "LiveRecipeRecording";
    public static string NormalizeVariables(ArtimationRecordedAction action, string variablesJson)
    {
        if(variablesJson.Length > 8192) throw Invalid();
        using var variables = JsonDocument.Parse(variablesJson);
        if(variables.RootElement.ValueKind != JsonValueKind.Object) throw Invalid();
        using var inputs = JsonDocument.Parse(action.InputsJson);
        if(action.ActionType != "browser.fill") {
            if(variables.RootElement.EnumerateObject().Any()) throw Invalid();
            return "{}";
        }
        var reference = inputs.RootElement.GetProperty("value").GetProperty("$ref").GetString()!;
        var name = reference["variables.".Length..];
        var values = variables.RootElement.EnumerateObject().ToArray();
        if(values.Length != 1 || values[0].Name != name || values[0].Value.ValueKind != JsonValueKind.String ||
            values[0].Value.GetString()!.Length > 4096) throw Invalid();
        // Values are private ephemeral browser input, never recorded workflow literals or audit metadata.
        return JsonSerializer.Serialize(variables.RootElement);
    }
    public static void RequireLease(ArtimationLiveRecordingLease lease, Guid target, Guid runner, Guid machine, DateTime now)
    {
        ArtimationRecordingRules.ValidateContext(lease.Context, now);
        if(lease.Context.TargetOrganizationId != target || lease.RunnerInstanceId != runner || lease.TargetMachineId != machine ||
            lease.RequestId == Guid.Empty || lease.AttemptId == Guid.Empty || lease.LeaseToken == Guid.Empty ||
            lease.ClaimFingerprint.Length != 64) throw Invalid();
    }
    public static ArtimationValidationException Invalid() => new("artimation.recording.live.invalid", "Live recording contract is invalid or unavailable.");
}