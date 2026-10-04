using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;

namespace Arty.Api.Data.Tenant.Artifacts;

// Server-only quota intent. Transport never selects these owner, resource, storage or budget identities.
internal sealed record ArtifactStorageQuotaAdmission(
    Guid TargetOrganizationId, string OwnerKind, Guid OwnerResourceId, Guid OwnerId, Guid OperationId,
    Guid? BatchId, long ExpectedBytes, string ExpectedSha256,
    Guid StorageBindingId, string StorageBindingFingerprint, string OwnerFingerprint, DateTime AdmittedAtUtc);

internal static class ArtifactStorageQuotaOwnerKinds
{
    internal const string OrdinaryUpload = "OrdinaryUpload";
    internal const string InvocationStage = "InvocationStage";
    internal static bool IsKnown(string value) => value is OrdinaryUpload or InvocationStage;
}

internal static class ArtifactStorageQuotaReservationStates
{
    internal const string Reserved = "Reserved";
    internal const string CleanupPending = "CleanupPending";
    internal const string Materialized = "Materialized";
    internal const string Released = "Released";
    internal static bool IsCharged(string value) => value is Reserved or CleanupPending;
    internal static bool IsTerminal(string value) => value is Materialized or Released;
}

internal static class ArtifactStorageQuotaRules
{
    internal const int SchemaVersion = 1;
    internal static ArtifactStorageQuotaAdmission Normalize(ArtifactStorageQuotaAdmission value, ArtifactUploadLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (limits.MaxFileBytes <= 0 || limits.TenantQuotaBytes <= 0 || limits.MaxBatchBytes <= 0 ||
            limits.PartSizeBytes <= 0 || limits.MaximumPartCount <= 0 || limits.SessionLifetime <= TimeSpan.Zero)
            throw Invalid("artifact.storage_quota.configuration.invalid");
        var normalized = NormalizeStored(value);
        if (normalized.ExpectedBytes > limits.MaxFileBytes) throw Invalid("artifact.storage_quota.request.invalid");
        return normalized;
    }

    // Stored seals remain verifiable after deployment policy is reduced. Current
    // configured limits apply to new admission, never historical cleanup/replay.
    internal static ArtifactStorageQuotaAdmission NormalizeStored(ArtifactStorageQuotaAdmission value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!ArtifactStorageQuotaOwnerKinds.IsKnown(value.OwnerKind) || value.TargetOrganizationId == Guid.Empty ||
            value.OwnerResourceId == Guid.Empty || value.OwnerId == Guid.Empty || value.OperationId == Guid.Empty ||
            value.StorageBindingId == Guid.Empty || value.BatchId == Guid.Empty || value.ExpectedBytes <= 0 ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(value.ExpectedSha256) ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(value.StorageBindingFingerprint) ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(value.OwnerFingerprint))
            throw Invalid("artifact.storage_quota.request.invalid");
        if (value.OwnerKind == ArtifactStorageQuotaOwnerKinds.InvocationStage && value.BatchId.HasValue)
            throw Invalid("artifact.storage_quota.request.invalid");
        DateTime admitted;
        try { admitted = ArtimationInvocationOutputRules.Microseconds(value.AdmittedAtUtc); }
        catch (ArtimationInvocationOutputValidationException) { throw Invalid("artifact.storage_quota.request.invalid"); }
        return value with { AdmittedAtUtc = admitted };
    }
    internal static string Fingerprint(ArtifactStorageQuotaAdmission value) => ArtimationFingerprint.ComputeObject(new
    {
        SchemaVersion, value.TargetOrganizationId, value.OwnerKind, value.OwnerResourceId, value.OwnerId, value.OperationId,
        value.BatchId, value.ExpectedBytes, value.ExpectedSha256, value.StorageBindingId, value.StorageBindingFingerprint,
        value.OwnerFingerprint, value.AdmittedAtUtc
    });

    internal static string OrdinaryOwnerFingerprint(Arty.Api.Data.Tenant.Entities.ArtifactUploadSession value)
    {
        if (value.PartSizeBytes <= 0 || value.PartCount <= 0 || value.ExpectedBytes <= 0 ||
            value.PartCount != (value.ExpectedBytes - 1) / value.PartSizeBytes + 1 ||
            value.CreatedAtUtc != ArtimationInvocationOutputRules.Microseconds(value.CreatedAtUtc))
            throw Invalid("artifact.storage_quota.provenance.invalid");
        return ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion, value.Id, value.OrganizationId, value.AssessmentId, value.ArtifactId, value.OperationId,
            value.BatchId, value.OriginalFileName, value.NormalizedExtension, value.ContentType, value.ExpectedBytes, value.ExpectedSha256,
            value.PartSizeBytes, value.PartCount, value.StorageObjectKey, value.StorageBindingId, value.StorageBindingFingerprint,
            value.CreatedByUserId, value.ActorOrganizationId, value.AccessPath, value.Designation, value.AccessGrantId, value.CreatedAtUtc
        });
    }
    internal static string SettlementFingerprint(Arty.Api.Data.Tenant.Entities.ArtifactStorageAdmissionSettlement value) =>
        ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion, value.ReservationId, value.TargetOrganizationId, value.SequenceNumber, value.FromState, value.ToState,
            value.AdmissionFingerprint, value.ObservationFingerprint, value.ArtifactVersionId, value.OccurredAtUtc, value.ResultingConcurrencyToken
        });
    internal static bool Fits(long stored, long reserved, long legacy, long requested, long maximum) =>
        stored >= 0 && reserved >= 0 && legacy >= 0 && requested > 0 && maximum > 0 &&
        stored <= maximum - requested && reserved <= maximum - requested - stored &&
        legacy <= maximum - requested - stored - reserved;

    internal static ArtifactUploadValidationException Invalid(string code) => new(code,
        "Artifact storage admission could not be accepted with its exact server-owned identity and budget.");
}
