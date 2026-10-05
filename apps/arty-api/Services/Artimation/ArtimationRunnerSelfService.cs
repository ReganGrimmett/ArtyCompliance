using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerHeartbeatCommand(
    Guid ExpectedConcurrencyToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256);

public sealed class ArtimationRunnerSelfService(
    ArtimationRunnerWorkloadIdentityResolver identities, ArtimationRunnerRegistryService registry)
{
    public async Task<ArtimationRunnerDescriptor> GetAsync(HttpContext context, CancellationToken cancellationToken = default) =>
        (await identities.RequireAsync(context, cancellationToken)).Registration;

    public async Task<ArtimationRunnerDescriptor> HeartbeatAsync(HttpContext context,
        ArtimationRunnerHeartbeatCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var identity = await identities.RequireAsync(context, cancellationToken);
        var runner = identity.Registration;
        if (command.ExpectedConcurrencyToken == Guid.Empty || command.ProtocolVersion != ArtimationProtocol.CurrentVersion ||
            command.ProtocolVersion != runner.ProtocolVersion || command.ApplicationVersion != runner.ApplicationVersion ||
            command.BuildSha256 != runner.BuildSha256)
            throw new ArtimationRunnerWorkloadException(StatusCodes.Status409Conflict,
                "artimation.runner.build_or_protocol_mismatch", "Runner heartbeat must match its approved protocol and build.");
        await registry.HeartbeatAsync(runner.RunnerInstanceId, command.ExpectedConcurrencyToken, cancellationToken);
        // A concurrent disable must not return an apparently enabled workload descriptor.
        var verified=(await identities.RequireAsync(context,cancellationToken)).Registration;
        registry.ControlPlaneDb.SecurityAuditEvents.Add(new(){EventType="artimation.runner.authenticated_heartbeat",Outcome="Succeeded",TargetOrganizationId=verified.ScopeOrganizationId,AccessPath="RunnerWorkload",Reason=$"RunnerInstanceId={verified.RunnerInstanceId:D};WorkloadAuthenticated=True"});
        await registry.ControlPlaneDb.SaveChangesAsync(cancellationToken);
        return (await identities.RequireAsync(context,cancellationToken)).Registration;
    }
}