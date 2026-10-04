using System.Text.Json.Serialization;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;

namespace Arty.Api.Endpoints;

public static class ArtimationRunnerRequestSettlementEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record SettlementRequest(int ProtocolVersion, string ApplicationVersion, string BuildSha256);
    public static void MapArtimationRunnerRequestSettlementEndpoints(this WebApplication app)
    {
        app.MapPost("/api/artimation/runner/targets/{targetOrganizationId:guid}/requests/{requestId:guid}/settlement",
            async (HttpContext context, Guid targetOrganizationId, Guid requestId, SettlementRequest body,
                ArtimationRunnerRequestSettlementService service, CancellationToken ct) =>
            await ArtimationRunnerLeaseOperationEndpoints.ExecuteAsync(context, async () =>
            {
                var proof = await service.ReadAsync(context, targetOrganizationId, requestId,
                    new(body.ProtocolVersion, body.ApplicationVersion, body.BuildSha256), ct);
                return proof is null ? Results.NoContent() : Results.Ok(proof);
            })).RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy)
            .WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072));
    }
}