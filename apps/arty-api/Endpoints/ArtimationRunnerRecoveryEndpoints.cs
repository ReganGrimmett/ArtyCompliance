using System.Text.Json.Serialization;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;

namespace Arty.Api.Endpoints;

public static class ArtimationRunnerRecoveryEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record RecoveryRequest(int ProtocolVersion, string ApplicationVersion, string BuildSha256);
    public static void MapArtimationRunnerRecoveryEndpoints(this WebApplication app)
    {
        app.MapPost("/api/artimation/runner/targets/{targetOrganizationId:guid}/recover", async (HttpContext context,
            Guid targetOrganizationId, RecoveryRequest body, ArtimationRunnerRecoveryService service, CancellationToken ct) =>
            await ArtimationRunnerLeaseOperationEndpoints.ExecuteAsync(context, async () => Results.Ok(await service.RecoverAsync(context,
                targetOrganizationId, new(body.ProtocolVersion, body.ApplicationVersion, body.BuildSha256), ct))))
            .RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy)
            .WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072));
    }
}