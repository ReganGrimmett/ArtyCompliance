using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Storage;

namespace Arty.Api.Endpoints;

public static class ArtyManagedEvidenceTransferEndpoints
{
    public static void MapArtyManagedEvidenceTransfers(this WebApplication app)
    {
        // Not user/workload bearer endpoints. Canonical authorized admission mints a protected,
        // short-lived exact-object capability in a header, never in a URL, cookie or log payload.
        app.MapPut(ArtyManagedArtifactObjectStorageBackend.TransferRoute, async (HttpContext context,
            ArtyManagedArtifactObjectStorageBackend backend, OrganizationStorageBindingResolver resolver, CancellationToken ct) =>
        {
            SecureHeaders(context);
            try
            {
                if (!context.Request.IsHttps || context.Request.Headers[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader].Count != 1)
                    return Results.StatusCode(403);
                var token = context.Request.Headers[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader].ToString();
                await backend.RequireRegisteredTransferAsync(token, "Put", resolver, ct);
                context.Response.Headers.ETag = await backend.ReceivePartAsync(token, context.Request.Body, context.Request.ContentLength, ct);
                return Results.NoContent();
            }
            catch (ArtifactObjectStorageUnavailableException) { return Results.StatusCode(403); }
            catch (IOException) { return Results.StatusCode(503); }
            catch (UnauthorizedAccessException) { return Results.StatusCode(503); }
        }).AllowAnonymous();
        app.MapGet(ArtyManagedArtifactObjectStorageBackend.TransferRoute, async (HttpContext context,
            ArtyManagedArtifactObjectStorageBackend backend, OrganizationStorageBindingResolver resolver, CancellationToken ct) =>
        {
            SecureHeaders(context);
            try
            {
                if (!context.Request.IsHttps || context.Request.Headers[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader].Count != 1)
                    return Results.StatusCode(403);
                var token = context.Request.Headers[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader].ToString();
                await backend.RequireRegisteredTransferAsync(token, "Get", resolver, ct);
                var read = await backend.OpenDownloadAsync(token, ct);
                return Results.Stream(read.Content, read.ContentType, enableRangeProcessing: false);
            }
            catch (ArtifactObjectStorageUnavailableException) { return Results.StatusCode(403); }
            catch (IOException) { return Results.StatusCode(503); }
            catch (UnauthorizedAccessException) { return Results.StatusCode(503); }
        }).AllowAnonymous();
    }
    private static void SecureHeaders(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
    }
}