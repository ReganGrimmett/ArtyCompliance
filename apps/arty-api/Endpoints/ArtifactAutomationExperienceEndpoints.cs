using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;
using Arty.Api.Services;
using Arty.Application.Artimation;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Endpoints;
public static class ArtifactAutomationExperienceEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CheckpointRequest(Guid ExpectedArtifactConcurrencyToken, Guid? ExpectedConcurrencyToken, ArtifactAutomationUiDraft Draft);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CreateRecipeRequest(Guid ExpectedArtifactConcurrencyToken, Guid? ExpectedConcurrencyToken);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CopyRecipeBaselineRequest(Guid ExpectedArtifactConcurrencyToken, Guid ExpectedConfigurationConcurrencyToken,
        Guid ExpectedRecipeConcurrencyToken, Guid SourceRecipeId, Guid ExpectedSourceConcurrencyToken);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record PublishBindingRequest(Guid ExpectedArtifactConcurrencyToken, Guid ExpectedConcurrencyToken);
    public static void MapArtifactAutomationExperienceEndpoints(this WebApplication app)
    {
        var workspace = app.MapGroup("/api/organizations/{organizationId:guid}/artimation").EnforceTargetOrganizationBoundary();
        workspace.MapGet("/artifact-automations", async
            (Guid organizationId, int? skip, int? take, string? query, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
        {
            try
            {
                var current = await security.GetCurrentAsync(ct); if (current is null) return Results.Unauthorized();
                // Resolve the authorized boundary before opening the Target database.
                Arty.Api.Services.Artimation.ArtimationWorkspaceAuthority.Require(current, organizationId, P.Automation.View);
                if (!current.HasPermission(ArtyPermissions.Artifact.View)) return Results.Forbid();
                await using var db = await resolver.CreateAsync(organizationId, ct);
                return (IResult)Results.Ok(await new ArtifactAutomationExperienceTenantService(db).InventoryAsync(organizationId, current, skip ?? 0, take ?? 25, query, ct));
            }
            catch (UnauthorizedAccessException) { return Results.Problem(statusCode: 403, title: "artimation.artifact_ui.forbidden"); }
            catch (ArtimationPolicyException error) { return Results.Problem(statusCode: 409, title: error.Code); }
            catch (JsonException) { return Results.Problem(statusCode: 409, title: "artimation.artifact_ui.invalid"); }
        }).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        workspace.MapGet("/artifact-context/{kind}/{referenceId:guid}", async
            (Guid organizationId, string kind, Guid referenceId, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
        {
            try
            {
                if (kind is not ("recipe" or "automation")) return Results.BadRequest();
                var current = await security.GetCurrentAsync(ct); if (current is null) return Results.Unauthorized();
                Arty.Api.Services.Artimation.ArtimationWorkspaceAuthority.Require(current, organizationId, P.Automation.View);
                if (!current.HasPermission(ArtyPermissions.Artifact.View)) return Results.Forbid();
                await using var db = await resolver.CreateAsync(organizationId, ct);
                return (IResult)Results.Ok(await new ArtifactAutomationExperienceTenantService(db).ContextsAsync(organizationId, referenceId, kind == "recipe", current, ct));
            }
            catch (UnauthorizedAccessException) { return Results.Problem(statusCode: 403, title: "artimation.artifact_ui.forbidden"); }
            catch (ArtimationPolicyException error) { return Results.Problem(statusCode: 409, title: error.Code); }
            catch (JsonException) { return Results.Problem(statusCode: 409, title: "artimation.artifact_ui.invalid"); }
        }).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/automation-ui")
            .EnforceTargetOrganizationBoundary();
        group.MapGet("/runtime", (Guid organizationId, Guid artifactId, int? skip, int? take,
            TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
            WithAsync(organizationId, resolver, security, ct, (service, current) =>
                service.RuntimeAsync(organizationId, artifactId, current, skip ?? 0, take ?? 25, ct)))
            .RequirePermission(P.Automation.View).RequirePermission(P.Runs.View).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapPost("/publish", PublishBindingAsync).RequirePermission(P.Automation.Edit).RequirePermission(P.Automation.Publish)
            .RequirePermission(ArtyPermissions.Artifact.Upload).RequirePermission(ArtyPermissions.Artifact.View)
            .RequirePermission(ArtifactDefinitionPermissions.Manage).RequirePermission(ArtifactDefinitionPermissions.Publish);
        group.MapGet("", ReadAsync).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapPost("/recipe", CreateRecipeAsync).RequirePermission(P.Automation.Edit).RequirePermission(ArtyPermissions.Artifact.Upload).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapPost("/recipe/copy-steps", CopyRecipeBaselineAsync).RequirePermission(P.Automation.Edit)
            .RequirePermission(ArtyPermissions.Artifact.Upload).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapPut("", SaveAsync).RequirePermission(P.Automation.Edit).RequirePermission(ArtyPermissions.Artifact.Upload)
            .RequirePermission(ArtyPermissions.Artifact.View);
    }
    private static Task<IResult> ReadAsync(Guid organizationId, Guid artifactId, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, CancellationToken ct) => WithAsync(organizationId, resolver, security, ct,
            (service, current) => service.ReadAsync(organizationId, artifactId, current, ct));
    private static Task<IResult> CreateRecipeAsync(Guid organizationId, Guid artifactId, CreateRecipeRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, CancellationToken ct) => WithAsync(organizationId, resolver, security, ct,
            (service, current) => service.CreateRecipeAsync(organizationId, artifactId, request.ExpectedArtifactConcurrencyToken,
                request.ExpectedConcurrencyToken, current, ct));
    private static Task<IResult> CopyRecipeBaselineAsync(Guid organizationId, Guid artifactId, CopyRecipeBaselineRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
        WithAsync(organizationId, resolver, security, ct, (service, current) => service.CopyRecipeBaselineAsync(
            organizationId, artifactId, request.ExpectedArtifactConcurrencyToken, request.ExpectedConfigurationConcurrencyToken,
            request.ExpectedRecipeConcurrencyToken, request.SourceRecipeId, request.ExpectedSourceConcurrencyToken, current, ct));
    private static Task<IResult> SaveAsync(Guid organizationId, Guid artifactId, CheckpointRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, CancellationToken ct) => WithAsync(organizationId, resolver, security, ct,
            (service, current) => service.SaveAsync(organizationId, artifactId, request.ExpectedArtifactConcurrencyToken,
                request.ExpectedConcurrencyToken, request.Draft, current, ct));
    private static Task<IResult> PublishBindingAsync(Guid organizationId, Guid artifactId, PublishBindingRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
        WithAsync(organizationId, resolver, security, ct, (service, current) => service.PublishCurrentBindingAsync(organizationId, artifactId,
            request.ExpectedArtifactConcurrencyToken, request.ExpectedConcurrencyToken, current, ct));
    private static async Task<IResult> WithAsync<T>(Guid target, TenantDbContextResolver resolver, ICurrentSecurityContext security,
        CancellationToken ct, Func<ArtifactAutomationExperienceTenantService, ActiveSecurityContext, Task<T>> operation)
    {
        try
        {
            var current = await security.GetCurrentAsync(ct); if (current is null) return Results.Unauthorized();
            if (current.TargetOrganizationId != target) return Results.Forbid();
            await using var db = await resolver.CreateAsync(target, ct);
            return Results.Ok(await operation(new(db), current));
        }
        catch (UnauthorizedAccessException) { return Results.Problem(statusCode: 403, title: "artimation.artifact_ui.forbidden"); }
        catch (ArtimationNotFoundException) { return Results.Problem(statusCode: 404, title: "artimation.artifact_ui.not_found"); }
        catch (ArtifactDefinitionConcurrencyException) { return Results.Problem(statusCode: 409, title: "artimation.artifact_binding.conflict"); }
        catch (ArtimationConcurrencyException) { return Results.Problem(statusCode: 409, title: "artimation.artifact_binding.conflict"); }
        catch (ArtifactDefinitionOperationValidationException error) { return Results.BadRequest(new { code = "artimation.artifact_binding.invalid", errors = error.Errors }); }
        catch (ArtimationValidationException) { return Results.Problem(statusCode: 400, title: "artimation.artifact_ui.invalid"); }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Problem(statusCode: 409, title: "artimation.artifact_ui.conflict"); }
        catch (ArtimationPolicyException error) { return Results.Problem(statusCode: 409, title: error.Code); }
        catch (JsonException) { return Results.Problem(statusCode: 409, title: "artimation.artifact_ui.invalid"); }
    }
}
