using System.Data.Common;
using System.Text.Json.Serialization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ArtimationRunnerLeaseOperationEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record LeaseRequest(Guid LeaseToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256)
    {
        internal ArtimationRunnerLeaseRequest ToEnvelope() => new(LeaseToken, ProtocolVersion, ApplicationVersion, BuildSha256);
    }
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record InvocationOutcomeRequest(Guid LeaseToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256,
        Guid ExpectedConcurrencyToken, bool Succeeded, string OutputsJson, string? FailureCode = null, string? FailureMessage = null)
    {
        internal ArtimationRunnerLeaseRequest ToEnvelope() => new(LeaseToken, ProtocolVersion, ApplicationVersion, BuildSha256);
    }

    public static void MapArtimationRunnerLeaseOperationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/artimation/runner/targets/{targetOrganizationId:guid}/jobs/{jobId:guid}/attempts/{attemptId:guid}")
            .RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy)
            .WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072));
        group.MapPost("/start", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId, LeaseRequest body,
            ArtimationRunnerLeaseOperationService service, CancellationToken ct) => await ExecuteAsync(context,
                async () => Results.Ok(await service.StartAsync(context, targetOrganizationId, jobId, attemptId, body.ToEnvelope(), ct))));
        group.MapPost("/heartbeat", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId, LeaseRequest body,
            ArtimationRunnerLeaseOperationService service, CancellationToken ct) => await ExecuteAsync(context,
                async () => Results.Ok(await service.HeartbeatAsync(context, targetOrganizationId, jobId, attemptId, body.ToEnvelope(), ct))));
        group.MapPost("/invocations/next", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId, LeaseRequest body,
            ArtimationRunnerLeaseOperationService service, CancellationToken ct) => await ExecuteAsync(context,
                async () => Results.Ok(await service.AdmitNextAsync(context, targetOrganizationId, jobId, attemptId, body.ToEnvelope(), ct))));
        group.MapPost("/invocations/{invocationId:guid}/outcome", async (HttpContext context, Guid targetOrganizationId, Guid jobId,
            Guid attemptId, Guid invocationId, InvocationOutcomeRequest body, ArtimationRunnerLeaseOperationService service, CancellationToken ct) =>
                await ExecuteAsync(context, async () => Results.Ok(await service.CompleteInvocationAsync(context, targetOrganizationId, jobId,
                    attemptId, body.ToEnvelope(), new ArtimationNativeActionResult(invocationId, body.ExpectedConcurrencyToken,
                        body.Succeeded, body.OutputsJson, body.FailureCode, body.FailureMessage), ct)))).WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072, IncludeJournalOutputEnvelope: true));
        // This endpoint accepts identifiers and the original transport lease only; no Job Succeeded/Retryable/failure/plan/evidence flag.
        group.MapPost("/complete", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId, LeaseRequest body,
            ArtimationRunnerLeaseOperationService service, CancellationToken ct) => await ExecuteAsync(context,
                async () => Results.Ok(await service.CompleteAsync(context, targetOrganizationId, jobId, attemptId, body.ToEnvelope(), ct))));
    }

    internal static async Task<IResult> ExecuteAsync(HttpContext context, Func<Task<IResult>> operation)
    {
        context.Response.Headers.CacheControl = "no-store";
        try { return await operation(); }
        catch (ArtimationRunnerWorkloadException exception) { return Denied(exception.StatusCode, exception.Code); }
        catch (ArtimationJobTenantException exception) { return Denied(exception.StatusCode, exception.Code); }
        catch (ArtimationDispatchException exception) { return Denied(exception.StatusCode, exception.Code); }
        catch (ArtimationConnectionAuthorityUnavailableException) { return Denied(503, "artimation.runner.operation.authority_unavailable"); }
        catch (ArtimationPolicyException exception) { return Denied(409, exception.Code); }
        catch (ArtimationNotFoundException) { return Denied(404, "artimation.runner.operation.not_found"); }
        catch (Exception exception) when (exception is DbException or DbUpdateException)
        { return Denied(503, "artimation.runner.operation.authority_unavailable"); }
    }
    private static IResult Denied(int status, string code) => Results.Problem(statusCode: status, title: code,
        detail: "The runner operation could not be completed with its current original lease authority.");
}