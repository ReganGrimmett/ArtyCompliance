using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerRecoveryRequest(int ProtocolVersion, string ApplicationVersion, string BuildSha256);
public sealed record ArtimationRunnerRecoveryControl(int ExaminedCount, int RecoveredCount);

public sealed class ArtimationRunnerRecoveryService(ArtimationRunnerWorkloadIdentityResolver identities,
    IArtimationConnectionControlPlaneScopeFactory controlPlanes, IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants,
    ArtimationRunnerLeaseOperationAuthority operationAuthority, ArtimationDispatcherTenantService dispatcher)
{
    internal async Task<ArtimationRunnerRecoveryControl> RecoverAsync(HttpContext request, Guid target,
        ArtimationRunnerRecoveryRequest envelope, CancellationToken ct = default)
    {
        var principal = ArtimationRunnerPrincipalValidator.FromRequest(request) ?? throw ArtimationRunnerLeaseOperationAuthority.Denied();
        var pin = await ArtimationRunnerWorkloadClaimPin.CreateAsync(request, identities, controlPlanes, ct);
        if (envelope.ProtocolVersion != ArtimationProtocol.CurrentVersion || envelope.ProtocolVersion != pin.Registration.ProtocolVersion ||
            envelope.ApplicationVersion != pin.Registration.ApplicationVersion || envelope.BuildSha256 != pin.Registration.BuildSha256)
            throw new ArtimationRunnerWorkloadException(409, "artimation.runner.build_or_protocol_mismatch",
                "Recovery must match its current approved protocol and build.");
        await operationAuthority.RequireTargetScopeAsync(pin.Registration, target, ct);
        await using var tenant = await runtimeTenants.OpenAsync(target, ct);
        var authority = new ArtimationRunnerRecoveryAuthority(controlPlanes);
        return await dispatcher.RecoverExpiredForWorkloadAsync(tenant.Db, target, pin,
            (job, attempt, token) => authority.RequireCurrentAsync(pin, principal, job, attempt, envelope, token), ct);
    }
}