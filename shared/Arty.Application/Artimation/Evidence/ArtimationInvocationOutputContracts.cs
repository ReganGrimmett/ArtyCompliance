using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;

namespace Arty.Application.Artimation.Evidence;

/// <summary>Immutable stored admission metadata, never a standalone operation credential.</summary>
public sealed record ArtimationInvocationOutputAdmission(
    int SchemaVersion, Guid StageId, Guid UploadOperationId,
    Guid TargetOrganizationId, Guid ExecutionBindingId, Guid ExecutionId,
    Guid JobId, Guid AttemptId, Guid RunnerInstanceId,
    Guid WorkloadBindingId, string WorkloadIdentityFingerprint, string LeaseFingerprint,
    string RunnerApplicationVersion, string RunnerBuildSha256,
    Guid InvocationId, Guid AdmissionInvocationToken,
    string InvocationKey, string FramePath, string NodeId, string ActionType, int ActionVersion,
    string BindingFingerprint, string PlanFingerprint, string InputFingerprint,
    Guid StorageBindingId, string StorageBindingFingerprint, int PartSizeBytes, int PartCount,
    ArtimationEvidenceOutputDescriptor Output,
    DateTime AdmittedAtUtc, DateTime ExpiresAtUtc);

/// <summary>Server-side storage observation format. Its public hash is integrity, not proof of provider validation.
/// Production creation requires the later private live storage/lease coordinator; never accept this as a caller manifest.</summary>
public sealed record ArtimationInvocationOutputObjectReceipt(
    int SchemaVersion, Guid StageId, string AdmissionFingerprint,
    string ObjectKey, string? ObjectVersionId, long FileSizeBytes, string Sha256Hex,
    string PartsFingerprint, DateTime VerifiedAtUtc);

/// <summary>Opaque lookup reference only; callers cannot supply storage or execution authority.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationInvocationOutputReceiptReference(Guid StageId, string ReceiptFingerprint);

public sealed class ArtimationInvocationOutputValidationException(string code) : Exception(
    "Artimation invocation output provenance is invalid.")
{
    public string Code { get; } = code;
}

public static class ArtimationInvocationOutputStageStates
{
    public const string Created = "Created";
    public const string Uploading = "Uploading";
    public const string Completing = "Completing";
    public const string Quarantined = "Quarantined";
    public const string Aborted = "Aborted";
    public const string Expired = "Expired";

    public static bool IsTerminal(string state) => state is Quarantined or Aborted or Expired;
    public static bool IsKnown(string state) => state is Created or Uploading or Completing or Quarantined or Aborted or Expired;
    public static bool CanTransition(string before, string after) => (before, after) switch
    {
        (Created, Uploading or Aborted or Expired) => true,
        (Uploading, Completing or Aborted or Expired) => true,
        (Completing, Quarantined or Aborted or Expired) => true,
        _ => false
    };
}

public static class ArtimationInvocationOutputRules
{
    public const int SchemaVersion = 1;
    public const int MaximumAdmissionBytes = 65536;
    private static readonly JsonSerializerOptions Json = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 32,
        PropertyNameCaseInsensitive = false
    };

    public static bool IsCanonicalHash(string? value) => value is { Length: 64 } &&
        value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    public static DateTime Microseconds(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc || value == DateTime.MinValue)
            throw Invalid("time.invalid");
        return new DateTime(value.Ticks - value.Ticks % 10, DateTimeKind.Utc);
    }

    public static string LeaseFingerprint(ArtimationInvocationLease lease)
    {
        ArgumentNullException.ThrowIfNull(lease);
        foreach (var id in new[] { lease.JobId, lease.AttemptId, lease.RunnerInstanceId, lease.LeaseToken })
            if (id == Guid.Empty) throw Invalid("lease.invalid");
        return ArtimationFingerprint.ComputeObject(new { SchemaVersion, lease.JobId, lease.AttemptId,
            lease.RunnerInstanceId, lease.LeaseToken });
    }

    public static ArtimationInvocationOutputAdmission Normalize(ArtimationInvocationOutputAdmission value)
    {
        try { return NormalizeCore(value); }
        catch (Exception error) when (error is ArtimationEvidenceValidationException or ArtimationValidationException or ArgumentException)
        { throw Invalid("declaration.invalid"); }
    }

    private static ArtimationInvocationOutputAdmission NormalizeCore(ArtimationInvocationOutputAdmission value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.SchemaVersion != SchemaVersion) throw Invalid("schema.invalid");
        foreach (var id in new[] { value.StageId, value.UploadOperationId, value.TargetOrganizationId,
            value.ExecutionBindingId, value.ExecutionId, value.JobId, value.AttemptId, value.RunnerInstanceId,
            value.WorkloadBindingId, value.InvocationId, value.AdmissionInvocationToken, value.StorageBindingId })
            if (id == Guid.Empty) throw Invalid("identity.invalid");
        foreach (var hash in new[] { value.WorkloadIdentityFingerprint, value.LeaseFingerprint, value.InvocationKey,
            value.BindingFingerprint, value.PlanFingerprint, value.InputFingerprint, value.StorageBindingFingerprint, value.RunnerBuildSha256 })
            if (!IsCanonicalHash(hash)) throw Invalid("fingerprint.invalid");
        if (string.IsNullOrWhiteSpace(value.RunnerApplicationVersion) ||
            value.RunnerApplicationVersion.Length > ArtimationProtocol.MaximumApplicationVersionLength ||
            value.RunnerApplicationVersion.Any(char.IsControl)) throw Invalid("runner.invalid");
        if (string.IsNullOrEmpty(value.NodeId) || value.NodeId.Length > 128 ||
            value.NodeId.Any(char.IsControl) || string.IsNullOrEmpty(value.ActionType) ||
            value.ActionType.Length > 128 || value.ActionType.Any(char.IsControl) || value.ActionVersion <= 0)
            throw Invalid("action.invalid");
        _ = ArtimationInvocationRules.NormalizeFramePath(value.FramePath);
        if (ArtimationInvocationRules.InvocationKey(value.JobId, value.PlanFingerprint, value.FramePath) != value.InvocationKey)
            throw Invalid("invocation.invalid");
        var admitted = Microseconds(value.AdmittedAtUtc);
        var expires = Microseconds(value.ExpiresAtUtc);
        if (expires <= admitted || expires - admitted > ArtifactUploadLimits.Default.SessionLifetime)
            throw Invalid("time.invalid");

        ArgumentNullException.ThrowIfNull(value.Output);
        var metadata = value.Output.SourceMetadataJson;
        if (string.IsNullOrWhiteSpace(metadata)) metadata = "{}";
        RejectPrivateMetadata(ParseObject(metadata));
        // Reuse the established upload/evidence extension, content type, hash, metadata and byte ceilings.
        // Primary selection belongs to later whole-materialization policy, not a single stage.
        var output = ArtimationEvidenceRules.NormalizeOutputs(
            [value.Output with { IsPrimary = true, SourceMetadataJson = metadata }])[0] with
        { IsPrimary = value.Output.IsPrimary, ObservedAtUtc = Microseconds(value.Output.ObservedAtUtc) };
        if (output.ObservedAtUtc > admitted) throw Invalid("time.invalid");
        // Historical reads preserve the admitted transfer plan, independently of current provider limits.
        if (value.PartSizeBytes <= 0 || value.PartCount is < 1 or > 10000 ||
            value.PartCount != (output.FileSizeBytes - 1) / value.PartSizeBytes + 1)
            throw Invalid("part_plan.invalid");
        var normalized = value with { Output = output, AdmittedAtUtc = admitted, ExpiresAtUtc = expires };
        if (Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(normalized, Json)) > MaximumAdmissionBytes)
            throw Invalid("payload.limit");
        return normalized;
    }

    public static string SerializeAdmission(ArtimationInvocationOutputAdmission value) =>
        ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(Normalize(value), Json));

    public static ArtimationInvocationOutputAdmission ReadAdmission(string json)
    {
        _ = ParseObject(json);
        try { return Normalize(JsonSerializer.Deserialize<ArtimationInvocationOutputAdmission>(json, Json)
            ?? throw Invalid("payload.invalid")); }
        catch (JsonException) { throw Invalid("payload.invalid"); }
    }

    public static string ComputeAdmissionFingerprint(ArtimationInvocationOutputAdmission value) =>
        ArtimationFingerprint.ComputeObject(Normalize(value));

    public static string ObjectKey(ArtimationInvocationOutputAdmission value)
    {
        var normalized = Normalize(value);
        return $"quarantine/{normalized.TargetOrganizationId:N}/artimation-invocations/{normalized.StageId:N}/{normalized.UploadOperationId:N}";
    }

    public static ArtimationInvocationOutputObjectReceipt NormalizeReceipt(
        ArtimationInvocationOutputAdmission admission, ArtimationInvocationOutputObjectReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        var normalized = Normalize(admission);
        if (receipt.SchemaVersion != SchemaVersion || receipt.StageId != normalized.StageId ||
            receipt.AdmissionFingerprint != ComputeAdmissionFingerprint(normalized) ||
            receipt.ObjectKey != ObjectKey(normalized) || receipt.FileSizeBytes != normalized.Output.FileSizeBytes ||
            receipt.Sha256Hex != normalized.Output.Sha256Hex || !IsCanonicalHash(receipt.Sha256Hex) || !IsCanonicalHash(receipt.PartsFingerprint))
            throw Invalid("receipt.invalid");
        if (receipt.ObjectVersionId is { } version &&
            (string.IsNullOrWhiteSpace(version) || version.Length > 512 || version.Any(char.IsControl) ||
             Uri.TryCreate(version, UriKind.Absolute, out _)))
            throw Invalid("receipt.invalid");
        var verified = Microseconds(receipt.VerifiedAtUtc);
        if (verified < normalized.AdmittedAtUtc || verified >= normalized.ExpiresAtUtc)
            throw Invalid("time.invalid");
        return receipt with { VerifiedAtUtc = verified };
    }

    public static string ComputeReceiptFingerprint(ArtimationInvocationOutputAdmission admission,
        ArtimationInvocationOutputObjectReceipt receipt) => ArtimationFingerprint.ComputeObject(NormalizeReceipt(admission, receipt));

    public static string ComputePartsFingerprint(ArtimationInvocationOutputAdmission admission,
        IReadOnlyList<ArtifactObjectStorageCompletedPart> parts)
    {
        var normalized = Normalize(admission);
        ArgumentNullException.ThrowIfNull(parts);
        if (parts.Count != normalized.PartCount) throw Invalid("part.invalid");
        var pinned = new ArtifactObjectStorageCompletedPart[normalized.PartCount];
        for (var index = 0; index < pinned.Length; index++)
        {
            var part = parts[index] ?? throw Invalid("part.invalid");
            ValidatePart(normalized.PartSizeBytes, part.PartNumber, part.Bytes, part.Sha256, part.ProviderETag);
            if (part.PartNumber != index + 1 ||
                part.Bytes != Math.Min(normalized.Output.FileSizeBytes - (long)index * normalized.PartSizeBytes, normalized.PartSizeBytes))
                throw Invalid("part.invalid");
            pinned[index] = part with { };
        }
        // The same canonical provider completion manifest is pinned by private I/O.
        // This hash remains integrity metadata, never independent authority or proof.
        return ArtimationFingerprint.ComputeObject(pinned);
    }
    public static void ValidatePart(int partSizeBytes, int number, long bytes, string sha256, string providerETag)
    {
        if (number is < 1 || number > 10000 ||
            bytes is <= 0 || partSizeBytes <= 0 || bytes > partSizeBytes || !IsCanonicalHash(sha256) ||
            string.IsNullOrWhiteSpace(providerETag) || providerETag.Length > 512 ||
            providerETag.Any(char.IsControl) || Uri.TryCreate(providerETag, UriKind.Absolute, out _))
            throw Invalid("part.invalid");
    }

    private static JsonElement ParseObject(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > MaximumAdmissionBytes)
            throw Invalid("payload.limit");
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32 });
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw Invalid("payload.invalid");
            InspectDuplicates(document.RootElement);
            return document.RootElement.Clone();
        }
        catch (JsonException) { throw Invalid("payload.invalid"); }
    }

    private static void RejectPrivateMetadata(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var property in element.EnumerateObject()) RejectPrivateMetadata(property.Value);
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) RejectPrivateMetadata(item);
        else if (element.ValueKind == JsonValueKind.String)
        {
            var value = element.GetString() ?? string.Empty;
            if (value.Contains("secretref:", StringComparison.OrdinalIgnoreCase) ||
                Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)))
                throw Invalid("metadata.private");
        }
    }
    private static void InspectDuplicates(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw Invalid("payload.invalid");
                InspectDuplicates(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) InspectDuplicates(item);
    }

    private static ArtimationInvocationOutputValidationException Invalid(string suffix) =>
        new("artimation.output_stage." + suffix);
}
