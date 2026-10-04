using System.Data.Common;
using System.Text.Json.Serialization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

/// <summary>Workload-only self operations. Claim/execution routes require the next lease coordinator batch.</summary>
public static class ArtimationRunnerOperationEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record RunnerHeartbeatRequest(Guid ExpectedConcurrencyToken, int ProtocolVersion,
        string ApplicationVersion, string BuildSha256);

    public static void MapArtimationRunnerOperationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/artimation/runner")
            .RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy);
        group.MapGet("/self", async (HttpContext context, ArtimationRunnerSelfService service,
            CancellationToken cancellationToken) => await ExecuteAsync(async () =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return Results.Ok(await service.GetAsync(context, cancellationToken));
            }));
        group.MapPost("/heartbeat", async (HttpContext context, RunnerHeartbeatRequest request,
            ArtimationRunnerSelfService service, CancellationToken cancellationToken) => await ExecuteAsync(async () =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return Results.Ok(await service.HeartbeatAsync(context, new ArtimationRunnerHeartbeatCommand(
                    request.ExpectedConcurrencyToken, request.ProtocolVersion, request.ApplicationVersion, request.BuildSha256),
                    cancellationToken));
            }));
    }

    internal static async Task<IResult> ExecuteAsync(Func<Task<IResult>> operation)
    {
        try { return await operation(); }
        catch (ArtimationRunnerWorkloadException exception)
        {
            return Results.Problem(statusCode: exception.StatusCode, title: exception.Code, detail: exception.Message);
        }
        catch (ArtimationRunnerRegistryException)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "artimation.runner.registration_conflict",
                detail: "Runner registration changed or conflicts with its current approved authority.");
        }
        catch (Exception exception) when (exception is DbException or DbUpdateException)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "artimation.runner.workload.unavailable",
                detail: "Runner workload authority is temporarily unavailable.");
        }
    }
}