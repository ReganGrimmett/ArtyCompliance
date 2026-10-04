using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationPowerShellRuntimeBinder
{
    internal Task<ArtimationPublishedScriptDeliveryFence> AcquirePreparedDeliveriesAsync(TenantDbContext db, Guid target,
        ArtimationInvocationLease lease, IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken cancellationToken)
    {
        if (_scriptSourceResolver is not IArtimationPublishedScriptDeliveryFenceSource source)
            throw new ArtimationJobTenantException(503, "artimation.script.runtime.source_authority_unavailable",
                "Governed Script source authority is temporarily unavailable.");
        return source.AcquireDeliveriesAsync(db, target, lease, requests, cancellationToken);
    }
}
