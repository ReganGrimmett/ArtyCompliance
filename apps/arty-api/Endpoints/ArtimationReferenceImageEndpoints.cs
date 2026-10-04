using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Storage;
using Arty.Api.Services.Authority;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationReferenceImageEndpoints
{
    public sealed record ConcurrencyRequest(Guid ExpectedConcurrencyToken);
    public sealed record CompletionRequest(Guid ExpectedConcurrencyToken, string ProviderETag);

    public static void MapArtimationReferenceImageEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artimation/recipes/{recipeDefinitionId:guid}")
            .EnforceTargetOrganizationBoundary();
        group.MapPost("/recordings/{sessionId:guid}/reference-images/{nodeId}", AdmitAsync)
            .RequirePermission(ArtyPermissions.Artimation.Automation.Edit)
            .RequirePermission(ArtyPermissions.Artimation.Validation.Test);
        group.MapGet("/reference-images", ListAsync).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapGet("/reference-images/{imageVersionId:guid}", GetAsync).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapPost("/reference-images/{imageVersionId:guid}/upload-part", AuthorizeUploadAsync)
            .RequirePermission(ArtyPermissions.Artimation.Automation.Edit);
        group.MapPost("/reference-images/{imageVersionId:guid}/complete", CompleteAsync)
            .RequirePermission(ArtyPermissions.Artimation.Automation.Edit);
        group.MapPost("/reference-images/{imageVersionId:guid}/abort", AbortAsync)
            .RequirePermission(ArtyPermissions.Artimation.Automation.Edit);
        group.MapPost("/reference-images/{imageVersionId:guid}/download", DownloadAsync)
            .RequirePermission(ArtyPermissions.Artimation.Automation.View);
    }

    private static Task<IResult> AdmitAsync(Guid organizationId, Guid recipeDefinitionId, Guid sessionId,
        string nodeId, Guid requestId, Guid expectedRecordingToken, HttpRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtifactObjectStorageBindingSessionFactory storage, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, ArtyPermissions.Artimation.Automation.Edit, true, resolver, security, storage,
            cancellationToken, async (service, actor) => Results.Ok(await service.AdmitAsync(recipeDefinitionId, sessionId,
                requestId, expectedRecordingToken, nodeId, await ReadPngAsync(request, cancellationToken), actor, cancellationToken)));

    private static Task<IResult> ListAsync(Guid organizationId, Guid recipeDefinitionId, int? skip, int? take,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtifactObjectStorageBindingSessionFactory storage,
        CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, ArtyPermissions.Artimation.Automation.View, false, resolver, security, storage,
            cancellationToken, async (service, actor) => Results.Ok(await service.ListAsync(recipeDefinitionId, actor,
                skip ?? 0, take ?? 50, cancellationToken)));

    private static Task<IResult> GetAsync(Guid organizationId, Guid recipeDefinitionId, Guid imageVersionId,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtifactObjectStorageBindingSessionFactory storage,
        CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, ArtyPermissions.Artimation.Automation.View, false, resolver, security, storage,
            cancellationToken, async (service, actor) => Results.Ok(await service.GetAsync(recipeDefinitionId, imageVersionId, actor, cancellationToken)));

    private static Task<IResult> AuthorizeUploadAsync(Guid organizationId, Guid recipeDefinitionId, Guid imageVersionId,
        ConcurrencyRequest request, TenantDbContextResolver resolver, ICurrentSecurityContext security,
        IArtifactObjectStorageBindingSessionFactory storage, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, ArtyPermissions.Artimation.Automation.Edit, false, resolver, security, storage,
            cancellationToken, async (service, actor) => Results.Ok(await service.AuthorizeUploadAsync(recipeDefinitionId,
                imageVersionId, request.ExpectedConcurrencyToken, actor, cancellationToken)));

    private static Task<IResult> CompleteAsync(Guid organizationId, Guid recipeDefinitionId, Guid imageVersionId,
        CompletionRequest request, TenantDbContextResolver resolver, ICurrentSecurityContext security,
        IArtifactObjectStorageBindingSessionFactory storage, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, ArtyPermissions.Artimation.Automation.Edit, false, resolver, security, storage,
            cancellationToken, async (service, actor) => Results.Ok(await service.CompleteAsync(recipeDefinitionId,
                imageVersionId, request.ExpectedConcurrencyToken, request.ProviderETag, actor, cancellationToken)));

    private static Task<IResult> AbortAsync(Guid organizationId, Guid recipeDefinitionId, Guid imageVersionId,
        ConcurrencyRequest request, TenantDbContextResolver resolver, ICurrentSecurityContext security,
        IArtifactObjectStorageBindingSessionFactory storage, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, ArtyPermissions.Artimation.Automation.Edit, false, resolver, security, storage,
            cancellationToken, async (service, actor) => Results.Ok(await service.AbortAsync(recipeDefinitionId,
                imageVersionId, request.ExpectedConcurrencyToken, actor, cancellationToken)));

    private static Task<IResult> DownloadAsync(Guid organizationId, Guid recipeDefinitionId, Guid imageVersionId,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtifactObjectStorageBindingSessionFactory storage,
        CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, ArtyPermissions.Artimation.Automation.View, false, resolver, security, storage,
            cancellationToken, async (service, actor) => Results.Ok(await service.AuthorizeDownloadAsync(recipeDefinitionId,
                imageVersionId, actor, cancellationToken)));

    private static async Task<IResult> WithServiceAsync(Guid organizationId, string permission, bool test,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtifactObjectStorageBindingSessionFactory storage,
        CancellationToken cancellationToken, Func<ArtimationReferenceImageTenantService, ArtimationActorContext, Task<IResult>> operation)
    {
        try
        {
            var actor = ArtimationRecorderAuthority.RequireOwner(await security.GetCurrentAsync(cancellationToken),
                organizationId, permission, test);
            await using var db = await resolver.CreateAsync(organizationId, cancellationToken);
            return await operation(new(db, storage), actor);
        }
        catch (UnauthorizedAccessException) { return Problem(403, "forbidden"); }
        catch (ArtimationNotFoundException) { return Problem(404, "not_found"); }
        catch (ArtimationConcurrencyException) { return Problem(409, "concurrency"); }
        catch (ArtimationValidationException) { return Problem(400, "invalid"); }
        catch (ArtimationPolicyException) { return Problem(409, "policy"); }
        catch (OrganizationDataAuthorityUnavailableException) { return Problem(503, "authority_unavailable"); }
        catch (ArtifactObjectStorageUnavailableException) { return Problem(503, "storage_unavailable"); }
        catch (NotSupportedException) { return Problem(503, "storage_unavailable"); }
        catch (BadHttpRequestException exception) { return Problem(exception.StatusCode, "body_invalid"); }
    }
    private static IResult Problem(int status, string code) => Results.Problem(statusCode: status,
        title: "artimation.reference_image." + code, detail: "Reference image is unavailable or invalid in this owner, Recipe or storage context.");

    internal static async Task<byte[]> ReadPngAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (!string.Equals(request.ContentType, "image/png", StringComparison.OrdinalIgnoreCase))
            throw new BadHttpRequestException("PNG body required.", 415);
        if (request.ContentLength > ArtimationReferenceImageRules.MaximumBytes)
            throw new BadHttpRequestException("Bounded PNG body required.", 413);
        using var content = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var remaining = ArtimationReferenceImageRules.MaximumBytes - (int)content.Length;
            var read = await request.Body.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, remaining + 1)), cancellationToken);
            if (read == 0) break;
            if (read > remaining) throw new BadHttpRequestException("Bounded PNG body required.", 413);
            content.Write(buffer, 0, read);
        }
        return content.ToArray();
    }
}