using System.Text.Json.Serialization;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;

namespace Arty.Api.Endpoints;

public static class ArtimationRunnerClaimOperationEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ClaimRequest(Guid RequestId, int ProtocolVersion, string ApplicationVersion, string BuildSha256)
    {
        internal ArtimationRunnerClaimRequestEnvelope ToEnvelope() => new(RequestId, ProtocolVersion, ApplicationVersion, BuildSha256);
    }

    public static void MapArtimationRunnerClaimOperationEndpoints(this WebApplication app)
    {
        app.MapPost("/api/artimation/runner/targets/{targetOrganizationId:guid}/claim", async (HttpContext context,
            Guid targetOrganizationId, ClaimRequest body, ArtimationRunnerClaimOperationService service, CancellationToken ct) =>
            await ArtimationRunnerLeaseOperationEndpoints.ExecuteAsync(context, async () =>
            {
                var result = await service.ClaimAsync(context, targetOrganizationId, body.ToEnvelope(), ct);
                return result is null ? Results.NoContent() : Results.Ok(result);
            }))
            .RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy)
            .WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072));
    }
}