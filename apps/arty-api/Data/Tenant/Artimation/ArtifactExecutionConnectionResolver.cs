using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Web;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Data.Tenant.Artimation;

// Normal Artifact actions never accept Connection authority from the browser.
internal static class ArtifactExecutionConnectionResolver
{
    internal static async Task<(Guid ConnectionId, Guid VersionId)> ResolveAsync(TenantDbContext db, Guid target,
        Guid? configured, string service, IReadOnlyList<string> clouds, IReadOnlyList<string> hosts, CancellationToken ct, bool exactHosts = true)
    {
        var candidates = from connection in db.ArtimationConnections.AsNoTracking()
                         join version in db.ArtimationConnectionVersions.AsNoTracking() on connection.Id equals version.ArtimationConnectionId
                         where connection.TargetOrganizationId == target && connection.Status == "Active" && connection.ServiceType == service &&
                               connection.CurrentPublishedVersionNumber == version.VersionNumber && (!configured.HasValue || connection.Id == configured)
                         select new { Connection = connection, Version = version };
        var rows = await candidates.Take(101).ToArrayAsync(ct);
        if (rows.Length > 100) throw Unavailable();
        var approvedHosts = WebRunnerRules.NormalizeAllowedHosts(hosts);
        var matching = rows.Where(x => clouds.Contains(x.Version.CloudEnvironment, StringComparer.Ordinal) &&
            (exactHosts ? approvedHosts.SetEquals(WebRunnerRules.NormalizeAllowedHosts(ArtimationGovernanceRules.DeserializeStringArray(x.Version.ApprovedHostsJson))) : approvedHosts.IsSubsetOf(WebRunnerRules.NormalizeAllowedHosts(ArtimationGovernanceRules.DeserializeStringArray(x.Version.ApprovedHostsJson))))).ToArray();
        if (matching.Length != 1) throw Unavailable();
        return (matching[0].Connection.Id, matching[0].Version.Id);
    }
    private static ArtimationPolicyException Unavailable() => new("artimation.artifact.connection_unavailable",
        "An administrator must configure one approved Connection matching this automation's service, cloud and destinations. No Connection selection is needed when running.");
}