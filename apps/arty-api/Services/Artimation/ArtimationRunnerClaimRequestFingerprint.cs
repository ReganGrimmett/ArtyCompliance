using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;

namespace Arty.Api.Services.Artimation;

internal sealed record ArtimationRunnerClaimRequestEnvelope(
    Guid RequestId, int ProtocolVersion, string ApplicationVersion, string BuildSha256);

/// <summary>A versioned normalized request seal, not a source of workload or tenant authority.</summary>
internal static class ArtimationRunnerClaimRequestFingerprint
{
    internal static string Compute(Guid targetOrganizationId, Guid workloadBindingId,
        string workloadIdentityFingerprint, ArtimationRunnerClaimRequestEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (targetOrganizationId == Guid.Empty || workloadBindingId == Guid.Empty || request.RequestId == Guid.Empty ||
            !IsCanonicalFingerprint(workloadIdentityFingerprint) || request.ProtocolVersion != ArtimationProtocol.CurrentVersion ||
            string.IsNullOrWhiteSpace(request.ApplicationVersion) || request.ApplicationVersion.Length > 128 ||
            request.ApplicationVersion != request.ApplicationVersion.Trim() || !IsCanonicalFingerprint(request.BuildSha256))
            throw Invalid();
        return ArtimationFingerprint.ComputeObject(new
        {
            SchemaVersion = 1, TargetOrganizationId = targetOrganizationId,
            WorkloadBindingId = workloadBindingId, WorkloadIdentityFingerprint = workloadIdentityFingerprint,
            request.RequestId, request.ProtocolVersion, request.ApplicationVersion, request.BuildSha256
        });
    }

    internal static void RequireReceipt(ArtimationJobAttempt attempt, Guid targetOrganizationId,
        Guid originalBindingId, string originalIdentityFingerprint, ArtimationRunnerClaimRequestEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        var expected = Compute(targetOrganizationId, originalBindingId, originalIdentityFingerprint, request);
        if (attempt.WorkloadBindingId != originalBindingId || attempt.WorkloadIdentityFingerprint != originalIdentityFingerprint ||
            attempt.WorkloadClaimRequestId != request.RequestId || attempt.WorkloadClaimRequestFingerprint != expected ||
            attempt.RunnerApplicationVersion != request.ApplicationVersion || attempt.RunnerBuildSha256 != request.BuildSha256)
            throw new ArtimationDispatchException("artimation.dispatch.claim_request.conflict",
                "The original claim request does not match this immutable attempt.");
    }

    private static bool IsCanonicalFingerprint(string? value) => value is { Length: 64 } &&
        value.All(character => character is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    private static ArtimationDispatchException Invalid() => new("artimation.dispatch.claim_request.invalid",
        "A canonical claim request and original workload identity are required.");
}

/// <summary>Only an existing privately validated workload pin can mint this server-only request proof.</summary>
internal sealed class ArtimationRunnerWorkloadClaimRequestPin
{
    internal ArtimationRunnerWorkloadClaimPin Workload { get; }
    internal Guid TargetOrganizationId { get; }
    internal ArtimationRunnerClaimRequestEnvelope Request { get; }
    internal string Fingerprint { get; }
    private ArtimationRunnerWorkloadClaimRequestPin(ArtimationRunnerWorkloadClaimPin workload, Guid target,
        ArtimationRunnerClaimRequestEnvelope request, string fingerprint)
    { Workload = workload; TargetOrganizationId = target; Request = request; Fingerprint = fingerprint; }

    internal static ArtimationRunnerWorkloadClaimRequestPin Create(ArtimationRunnerWorkloadClaimPin workload,
        Guid targetOrganizationId, ArtimationRunnerClaimRequestEnvelope request)
    {
        ArgumentNullException.ThrowIfNull(workload);
        var fingerprint = ArtimationRunnerClaimRequestFingerprint.Compute(targetOrganizationId,
            workload.BindingId, workload.IdentityFingerprint, request);
        if (request.ProtocolVersion != workload.Registration.ProtocolVersion ||
            request.ApplicationVersion != workload.Registration.ApplicationVersion || request.BuildSha256 != workload.Registration.BuildSha256)
            throw ArtimationRunnerWorkloadIdentityResolver.Denied();
        return new(workload, targetOrganizationId, request, fingerprint);
    }
}