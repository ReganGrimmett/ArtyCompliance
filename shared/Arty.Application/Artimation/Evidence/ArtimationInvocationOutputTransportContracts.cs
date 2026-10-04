using System.Text.Json.Serialization;

namespace Arty.Application.Artimation.Evidence;

// Transport reports observed integrity only. Policy, Target, storage and names are server-derived.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationInvocationOutputObservation(string OutputKey, long FileSizeBytes,
    string Sha256Hex, DateTime ObservedAtUtc);

public sealed record ArtimationInvocationOutputTransferState(Guid StageId, string State, string OutputKey,
    int PartSizeBytes, int PartCount, DateTime ExpiresAtUtc, Guid ConcurrencyToken,
    ArtimationInvocationOutputReceiptReference? Receipt = null,
    IReadOnlyList<ArtimationInvocationOutputPartObservation>? Parts = null,
    ArtimationEvidenceOutputDescriptor? Output = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationInvocationOutputPartObservation(int PartNumber, long FileSizeBytes,
    string Sha256Hex, string ProviderETag);