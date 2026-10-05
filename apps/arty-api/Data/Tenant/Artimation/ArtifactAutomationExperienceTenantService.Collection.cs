using System.Text.Json;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;
public sealed record ArtifactCollectionConnection(Guid TargetOrganizationId, Guid ArtifactId, Guid ConcurrencyToken, Guid? ConnectionId, string? ConnectionName);
public sealed partial class ArtifactAutomationExperienceTenantService
{
    public async Task<ArtifactCollectionConnection> ReadCollectionConnectionAsync(Guid target, Guid artifact, ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, false); ArtimationWorkspaceAuthority.Require(current, target, P.Connection.View);
        await ArtifactAsync(target, artifact, ct);
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.ArtifactId == artifact && x.TargetOrganizationId == target, ct) ?? throw Invalid();
        var name = config.IntegrationConnectionId.HasValue ? await db.ArtimationConnections.AsNoTracking()
            .Where(x => x.Id == config.IntegrationConnectionId && x.TargetOrganizationId == target).Select(x => x.Key).SingleOrDefaultAsync(ct) : null;
        return new(target, artifact, config.ConcurrencyToken, config.IntegrationConnectionId, name);
    }
    public async Task<ArtifactCollectionConnection> SetCollectionConnectionAsync(Guid target, Guid artifact, Guid token, Guid connection,
        IArtimationConnectionExecutionAuthority authority, ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, true); ArtimationWorkspaceAuthority.Require(current, target, P.Connection.View);
        var owned = await ArtifactAsync(target, artifact, ct); if (owned.IsArchived || owned.PublicationState == "PendingApproval") throw Conflict();
        var config = await db.OrganizationArtifactConfigurations.SingleOrDefaultAsync(x => x.ArtifactId == artifact && x.TargetOrganizationId == target, ct) ?? throw Invalid();
        if (token == Guid.Empty || token != config.ConcurrencyToken) throw Conflict();
        var root = await db.ArtimationConnections.AsNoTracking().SingleOrDefaultAsync(x => x.Id == connection && x.TargetOrganizationId == target &&
            x.CurrentPublishedVersionNumber.HasValue && x.Status != "Retired", ct) ?? throw new ArtimationNotFoundException("Published collection Connection was not found.");
        var version = await db.ArtimationConnectionVersions.AsNoTracking().SingleAsync(x => x.ArtimationConnectionId == root.Id && x.VersionNumber == root.CurrentPublishedVersionNumber, ct);
        await authority.RequireAsync(db, target, root.Id, version.Id, version.Fingerprint, ct);
        if (config.ArtimationVersionId.HasValue)
        {
            var service = await db.ArtimationVersions.AsNoTracking().Where(x => x.Id == config.ArtimationVersionId).Select(x => x.ServiceType).SingleOrDefaultAsync(ct);
            if (service != root.ServiceType) throw new ArtimationPolicyException("artimation.collection.connection_service_mismatch", "Choose a Connection for the bound Recipe's service.");
        }
        if (config.IntegrationConnectionId != connection)
        {
            var previous = config.IntegrationConnectionId; config.IntegrationConnectionId = connection;
            config.ConcurrencyToken = Guid.NewGuid(); config.UpdatedAtUtc = DateTime.UtcNow;
            db.ArtimationAuditEvents.Add(new() { EventType = "artimation.artifact_collection.connection_selected", ConnectionId = connection,
                ConnectionVersionId = version.Id, UserId = current.UserId, ActorOrganizationId = current.ActorOrganizationId!.Value,
                TargetOrganizationId = target, AccessPath = current.AccessPath.ToString(), AccessGrantId = current.AccessGrantId,
                MetadataJson = JsonSerializer.Serialize(new { artifactId = artifact, previousConnectionId = previous, connectionId = connection }) });
            await db.SaveChangesAsync(ct);
        }
        return new(target, artifact, config.ConcurrencyToken, connection, root.Key);
    }
}