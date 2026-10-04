using System.Text.Json.Serialization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Evidence;

namespace Arty.Api.Endpoints;

public static class ArtimationInvocationOutputEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record BeginOutputRequest(Guid LeaseToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256,
        string OutputKey, long FileSizeBytes, string Sha256Hex, DateTime ObservedAtUtc)
    { internal ArtimationRunnerLeaseRequest Envelope() => new(LeaseToken, ProtocolVersion, ApplicationVersion, BuildSha256); }
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record OutputLeaseRequest(Guid LeaseToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256)
    { internal ArtimationRunnerLeaseRequest Envelope() => new(LeaseToken, ProtocolVersion, ApplicationVersion, BuildSha256); }
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record OutputPartRequest(Guid LeaseToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256,
        long FileSizeBytes, string Sha256Hex, string ProviderETag)
    { internal ArtimationRunnerLeaseRequest Envelope() => new(LeaseToken, ProtocolVersion, ApplicationVersion, BuildSha256); }
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record OutputTransitionRequest(Guid LeaseToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256,
        Guid ExpectedConcurrencyToken)
    { internal ArtimationRunnerLeaseRequest Envelope() => new(LeaseToken, ProtocolVersion, ApplicationVersion, BuildSha256); }

    public static void MapArtimationInvocationOutputEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/artimation/runner/targets/{targetOrganizationId:guid}/jobs/{jobId:guid}/attempts/{attemptId:guid}/invocations/{invocationId:guid}/outputs")
            .RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy)
            .WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(32768));
        group.MapPost("/begin", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId, Guid invocationId,
            BeginOutputRequest body, ArtimationInvocationOutputService service, CancellationToken ct) => await ExecuteAsync(context,
                async () => Results.Ok(await service.StartAsync(context, targetOrganizationId, jobId, attemptId, body.Envelope(), invocationId,
                    new(body.OutputKey, body.FileSizeBytes, body.Sha256Hex, body.ObservedAtUtc), ct))));
        group.MapPost("/{stageId:guid}/state", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId,
            Guid invocationId, Guid stageId, OutputLeaseRequest body, ArtimationInvocationOutputService service, CancellationToken ct) =>
            await ExecuteAsync(context, async () => Results.Ok(await service.GetAsync(context, targetOrganizationId, jobId, attemptId,
                body.Envelope(), invocationId, stageId, ct))));
        group.MapPost("/{stageId:guid}/parts/{partNumber:int}/authorize", async (HttpContext context, Guid targetOrganizationId,
            Guid jobId, Guid attemptId, Guid invocationId, Guid stageId, int partNumber, OutputLeaseRequest body,
            ArtimationInvocationOutputService service, CancellationToken ct) => await ExecuteAsync(context,
                async () => Results.Ok(await service.AuthorizePartAsync(context, targetOrganizationId, jobId, attemptId,
                    body.Envelope(), invocationId, stageId, partNumber, ct))));
        group.MapPost("/{stageId:guid}/parts/{partNumber:int}/record", async (HttpContext context, Guid targetOrganizationId,
            Guid jobId, Guid attemptId, Guid invocationId, Guid stageId, int partNumber, OutputPartRequest body,
            ArtimationInvocationOutputService service, CancellationToken ct) => await ExecuteAsync(context,
                async () => Results.Ok(await service.RecordPartAsync(context, targetOrganizationId, jobId, attemptId,
                    body.Envelope(), invocationId, stageId, new(partNumber, body.FileSizeBytes, body.Sha256Hex, body.ProviderETag), ct))));
        group.MapPost("/{stageId:guid}/complete", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId,
            Guid invocationId, Guid stageId, OutputTransitionRequest body, ArtimationInvocationOutputService service, CancellationToken ct) =>
            await ExecuteAsync(context, async () => Results.Ok(await service.CompleteAsync(context, targetOrganizationId, jobId, attemptId,
                body.Envelope(), invocationId, stageId, body.ExpectedConcurrencyToken, ct))));
        group.MapPost("/{stageId:guid}/abort", async (HttpContext context, Guid targetOrganizationId, Guid jobId, Guid attemptId,
            Guid invocationId, Guid stageId, OutputTransitionRequest body, ArtimationInvocationOutputService service, CancellationToken ct) =>
            await ExecuteAsync(context, async () => Results.Ok(await service.AbortAsync(context, targetOrganizationId, jobId, attemptId,
                body.Envelope(), invocationId, stageId, body.ExpectedConcurrencyToken, ct))));
    }
    private static async Task<IResult> ExecuteAsync(HttpContext context, Func<Task<IResult>> operation)
    {
        context.Response.Headers.CacheControl = "no-store";
        try { return await ArtimationRunnerLeaseOperationEndpoints.ExecuteAsync(context, operation); }
        catch (ArtifactUploadConcurrencyException) { return Problem(409, "artimation.output_stage.concurrency_conflict"); }
        catch (ArtifactObjectStorageUnavailableException) { return Problem(503, "artimation.output_stage.storage_unavailable"); }
        catch (ArtifactUploadValidationException exception) { return Problem(400, exception.Code); }
        catch (ArtimationInvocationOutputValidationException exception) { return Problem(409, exception.Code); }
        catch (ArtimationEvidenceValidationException exception) { return Problem(400, exception.Code); }
    }
    private static IResult Problem(int status, string code) => Results.Problem(statusCode: status, title: code,
        detail: "Invocation output transfer could not be completed with its original current authority.");
}