using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerLeaseRequestBodyLimit(int MaximumBytes, bool IncludeJournalOutputEnvelope = false);

/// <summary>Bound signed lease JSON before endpoint argument binding, including bodies without Content-Length.</summary>
public sealed class ArtimationRunnerLeaseBodyLimitMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var limit = context.GetEndpoint()?.Metadata.GetMetadata<ArtimationRunnerLeaseRequestBodyLimit>();
        if (limit is null) { await next(context); return; }
        // A UTF-8 JSON payload embedded as a JSON string can expand each input byte to a six-byte Unicode escape.
        // Use the same registered journal limits (or its established default) without reducing configured capability.
        var maximumBytes = limit.IncludeJournalOutputEnvelope
            ? checked(6 * (context.RequestServices.GetService<ArtimationInvocationJournalLimits>() ?? new()).Validate().MaximumPayloadBytes + limit.MaximumBytes)
            : limit.MaximumBytes;
        context.Response.Headers.CacheControl = "no-store";
        if (context.Request.ContentLength > maximumBytes) { await RejectAsync(context); return; }
        var original = context.Request.Body;
        await using var bounded = new MemoryStream();
        var bytes = new byte[8192];
        while (true)
        {
            var read = await original.ReadAsync(bytes.AsMemory(0, Math.Min(bytes.Length,
                maximumBytes + 1 - (int)bounded.Length)), context.RequestAborted);
            if (read == 0) break;
            await bounded.WriteAsync(bytes.AsMemory(0, read), context.RequestAborted);
            if (bounded.Length > maximumBytes) { await RejectAsync(context); return; }
        }
        bounded.Position = 0; context.Request.Body = bounded;
        try { await next(context); }
        finally { context.Request.Body = original; }
    }
    private static Task RejectAsync(HttpContext context) => Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge,
        title: "artimation.runner.operation.body_limit", detail: "The runner operation exceeds its bounded transport payload.")
        .ExecuteAsync(context);
}