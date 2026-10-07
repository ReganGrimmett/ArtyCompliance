using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Auditing;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ArtimationRunScheduleEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ScheduleSelectionRequest(Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId,
        Guid? ConnectionId = null, Guid? ConnectionVersionId = null, Guid? ArtifactId = null, Guid? AssessmentId = null, int? MaxAttempts = null,
        int? RetryBaseDelaySeconds = null, int? TimeoutSeconds = null, string InitialVariablesJson = "{}",
        ArtimationJobEndpoints.ManualRunLimitsRequest? SchedulingLimits = null);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record RecurrenceRequest(DateTime AnchorUtc, string TimeZoneId, string? RecurrenceRule = null,
        DateTime? EndsAtUtc = null, string MisfirePolicy = "CoalesceLatest", int MaximumCatchUpOccurrences = 1,
        string OverlapPolicy = "SkipWhileActive", int MaximumConcurrentRuns = 1, int MisfireGraceSeconds = 300);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ScheduleDraftRequest(string Name, ScheduleSelectionRequest Selection, RecurrenceRequest Recurrence);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CreateScheduleRequest(string Key, ScheduleDraftRequest Draft);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record PublishScheduleVersionRequest(Guid ExpectedConcurrencyToken, ScheduleDraftRequest Draft);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ChangeScheduleStatusRequest(Guid ExpectedConcurrencyToken);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record PreviewScheduleRequest(ScheduleDraftRequest Draft, DateTime FromUtc, int Take = 25);

    public static void MapArtimationRunScheduleEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artimation/schedules").EnforceTargetOrganizationBoundary();
        group.MapGet("/capabilities", async (Guid organizationId, ICurrentSecurityContext contexts, CancellationToken ct) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, ct);
                ArtimationRunScheduleAuthority.Require(current, organizationId, current.AssessmentId, "Read");
                return Results.Ok(new {
                    TargetOrganizationId = organizationId,
                    Defaults = new ArtimationRunRecurrence(DateTime.UnixEpoch, "UTC", null),
                    MisfirePolicies = ArtimationRunScheduleRules.MisfirePolicies.Order().ToArray(),
                    OverlapPolicies = ArtimationRunScheduleRules.OverlapPolicies.Order().ToArray(),
                    ArtimationRunScheduleRules.MaximumPreviewOccurrences,
                    MaximumCatchUpOccurrences = 100, MaximumConcurrentRuns = 8, MaximumMisfireGraceSeconds = 86400
                });
            })).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapGet("", async (Guid organizationId, int? skip, int? take, string? query, string? status, Guid? artifactId,
            TenantDbContextResolver resolver, ICurrentSecurityContext contexts, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, current.AssessmentId, "Read");
                if (artifactId.HasValue && !current.HasPermission(ArtyPermissions.Artifact.View)) return Results.Forbid();
                await using var db = await resolver.CreateAsync(organizationId, token);
                return Results.Ok(await service.ListAsync(db, organizationId, current, skip ?? 0, take ?? 25, query, status, token, artifactId));
            })).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapGet("/{scheduleId:guid}", async (Guid organizationId, Guid scheduleId, Guid? artifactId, TenantDbContextResolver resolver,
            ICurrentSecurityContext contexts, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, current.AssessmentId, "Read");
                if (artifactId.HasValue && !current.HasPermission(ArtyPermissions.Artifact.View)) return Results.Forbid();
                await using var db = await resolver.CreateAsync(organizationId, token);
                return Results.Ok(await service.GetAsync(db, organizationId, scheduleId, current, token, artifactId));
            })).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapGet("/{scheduleId:guid}/versions", async (Guid organizationId, Guid scheduleId, int? skip, int? take, Guid? artifactId,
            TenantDbContextResolver resolver, ICurrentSecurityContext contexts, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, current.AssessmentId, "Read");
                if (artifactId.HasValue && !current.HasPermission(ArtyPermissions.Artifact.View)) return Results.Forbid();
                await using var db = await resolver.CreateAsync(organizationId, token);
                return Results.Ok(await service.HistoryAsync(db, organizationId, scheduleId, current, skip ?? 0, take ?? 25, token, artifactId));
            })).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapGet("/{scheduleId:guid}/versions/{versionId:guid}", async (Guid organizationId, Guid scheduleId, Guid versionId,
            TenantDbContextResolver resolver, ICurrentSecurityContext contexts, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, current.AssessmentId, "Read");
                await using var db = await resolver.CreateAsync(organizationId, token);
                return Results.Ok(await service.GetVersionAsync(db, organizationId, scheduleId, versionId, current, token));
            })).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapGet("/{scheduleId:guid}/audit", async (Guid organizationId, Guid scheduleId, int? skip, int? take,
            TenantDbContextResolver resolver, ICurrentSecurityContext contexts, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, current.AssessmentId, "Read");
                await using var db = await resolver.CreateAsync(organizationId, token);
                return Results.Ok(await service.AuditAsync(db, organizationId, scheduleId, current, skip ?? 0, take ?? 25, token));
            })).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapPost("/preview", async (Guid organizationId, PreviewScheduleRequest request, TenantDbContextResolver resolver,
            ICurrentSecurityContext contexts, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, request.Draft?.Selection?.AssessmentId, "Preview");
                await using var db = await resolver.CreateAsync(organizationId, token);
                var draft = await ToDraftAsync(db, organizationId, request.Draft, token);
                return Results.Ok(await service.PreviewAsync(db, organizationId, draft, current, request.FromUtc, request.Take, token));
            })).RequirePermission(ArtyPermissions.Artimation.Schedule.Manage);
        group.MapPost("", async (Guid organizationId, CreateScheduleRequest request, TenantDbContextResolver resolver,
            ICurrentSecurityContext contexts, ISecurityAuditWriter audit, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, request.Draft?.Selection?.AssessmentId, "Create");
                await using var db = await resolver.CreateAsync(organizationId, token);
                var draft = await ToDraftAsync(db, organizationId, request.Draft, token);
                var state = await service.CreateAsync(db, organizationId, new(ResolveCreateKey(request, draft), draft), current, token);
                await WriteAuditAsync(audit, current, state, "Created", ArtyPermissions.Artimation.Schedule.Manage, token);
                return Results.Ok(state);
            })).RequirePermission(ArtyPermissions.Artimation.Schedule.Manage);
        group.MapPost("/{scheduleId:guid}/versions", async (Guid organizationId, Guid scheduleId, PublishScheduleVersionRequest request,
            TenantDbContextResolver resolver, ICurrentSecurityContext contexts, ISecurityAuditWriter audit, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, request.Draft?.Selection?.AssessmentId, "Publish");
                await using var db = await resolver.CreateAsync(organizationId, token);
                var draft = await ToDraftAsync(db, organizationId, request.Draft, token);
                var state = await service.PublishVersionAsync(db, organizationId, new(scheduleId, request.ExpectedConcurrencyToken, draft), current, token);
                await WriteAuditAsync(audit, current, state, "VersionPublished", ArtyPermissions.Artimation.Schedule.Manage, token);
                return Results.Ok(state);
            })).RequirePermission(ArtyPermissions.Artimation.Schedule.Manage);
        MapStatus(group, "/{scheduleId:guid}/pause", "Pause", ArtyPermissions.Artimation.Schedule.Pause);
        MapStatus(group, "/{scheduleId:guid}/resume", "Resume", ArtyPermissions.Artimation.Schedule.Resume);
        MapStatus(group, "/{scheduleId:guid}/retire", "Retire", ArtyPermissions.Artimation.Schedule.Manage);
    }
    private static void MapStatus(RouteGroupBuilder group, string path, string operation, string permission) => group.MapPost(path,
        async (Guid organizationId, Guid scheduleId, ChangeScheduleStatusRequest request, TenantDbContextResolver resolver,
            ICurrentSecurityContext contexts, ISecurityAuditWriter audit, ArtimationRunScheduleService service, CancellationToken token) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(contexts, organizationId, token);
                ArtimationRunScheduleAuthority.Require(current, organizationId, current.AssessmentId, operation);
                await using var db = await resolver.CreateAsync(organizationId, token);
                var command = new ChangeArtimationRunScheduleStatusCommand(scheduleId, request.ExpectedConcurrencyToken);
                var state = operation switch
                {
                    "Pause" => await service.PauseAsync(db, organizationId, command, current, token),
                    "Resume" => await service.ResumeAsync(db, organizationId, command, current, token),
                    _ => await service.RetireAsync(db, organizationId, command, current, token)
                };
                await WriteAuditAsync(audit, current, state, operation, permission, token); return Results.Ok(state);
            })).RequirePermission(permission);
    internal static async Task<ArtimationRunScheduleDraft> ToDraftAsync(TenantDbContext db, Guid target,
        ScheduleDraftRequest? draft, CancellationToken token = default)
    {
        if (draft?.Selection is null || draft.Recurrence is null) throw new ArtimationRunScheduleException(400,
            "artimation.schedule.request.invalid", "A complete schedule selection and recurrence policy are required.");
        var selection = draft.Selection; var recurrence = draft.Recurrence;
        Guid connectionId; Guid connectionVersionId; Guid? configurationToken = null;
        if (selection.ArtifactId.HasValue)
        {
            if (selection.ArtifactId == Guid.Empty || selection.ConnectionId.HasValue || selection.ConnectionVersionId.HasValue)
                throw InvalidRequest();
            var artifact = await db.Artifacts.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == selection.ArtifactId && value.OwnerOrganizationId == target && value.OwnershipKind == "Organization" &&
                !value.IsArchived && !value.IsDeleted && value.CollectionMethod == "Automatic" && value.PublicationState != "PendingApproval", token);
            var configuration = artifact is null ? null : await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(value =>
                value.ArtifactId == artifact.Id && value.TargetOrganizationId == target, token);
            if (artifact is null || configuration is null || artifact.ArtifactDefinitionId != selection.ArtifactDefinitionId ||
                artifact.ArtifactDefinitionVersionId != selection.ArtifactDefinitionVersionId || !configuration.ArtimationDefinitionId.HasValue ||
                !configuration.ArtimationVersionId.HasValue) throw InvalidRequest();
            var publication = await db.ArtifactDefinitionVersions.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == selection.ArtifactDefinitionVersionId && value.ArtifactDefinitionId == selection.ArtifactDefinitionId &&
                value.ArtimationDefinitionId == configuration.ArtimationDefinitionId && value.ArtimationVersionId == configuration.ArtimationVersionId, token);
            var recipe = publication is null ? null : await db.ArtimationVersions.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == publication.ArtimationVersionId && value.ArtimationDefinitionId == publication.ArtimationDefinitionId, token);
            if (recipe is null) throw InvalidRequest();
            var resolved = await ArtifactExecutionConnectionResolver.ResolveAsync(db, target, configuration.IntegrationConnectionId,
                recipe.ServiceType, ArtimationGovernanceRules.DeserializeStringArray(recipe.SupportedCloudEnvironmentsJson),
                ArtimationGovernanceRules.DeserializeStringArray(recipe.DestinationHostsJson), token, exactHosts: false);
            connectionId = resolved.ConnectionId; connectionVersionId = resolved.VersionId; configurationToken = configuration.ConcurrencyToken;
        }
        else
        {
            if (!selection.ConnectionId.HasValue || selection.ConnectionId == Guid.Empty ||
                !selection.ConnectionVersionId.HasValue || selection.ConnectionVersionId == Guid.Empty) throw InvalidRequest();
            connectionId = selection.ConnectionId.Value; connectionVersionId = selection.ConnectionVersionId.Value;
        }
        var artifactContext = selection.ArtifactId.HasValue;
        var resolvedSelection = new ArtimationRunScheduleSelection(selection.ArtifactDefinitionId,
            selection.ArtifactDefinitionVersionId, connectionId,
            connectionVersionId, selection.AssessmentId, artifactContext ? null : selection.MaxAttempts,
            artifactContext ? null : selection.RetryBaseDelaySeconds, artifactContext ? null : selection.TimeoutSeconds,
            artifactContext ? "{}" : selection.InitialVariablesJson,
            artifactContext ? null : selection.SchedulingLimits?.ToLimits())
        { SelectionArtifactId = selection.ArtifactId, SelectionConfigurationToken = configurationToken };
        var resolvedRecurrence = artifactContext
            ? new ArtimationRunRecurrence(recurrence.AnchorUtc, recurrence.TimeZoneId, recurrence.RecurrenceRule,
                recurrence.EndsAtUtc)
            : new ArtimationRunRecurrence(recurrence.AnchorUtc, recurrence.TimeZoneId, recurrence.RecurrenceRule,
                recurrence.EndsAtUtc, recurrence.MisfirePolicy, recurrence.MaximumCatchUpOccurrences,
                recurrence.OverlapPolicy, recurrence.MaximumConcurrentRuns, recurrence.MisfireGraceSeconds);
        return new(draft.Name, resolvedSelection,
            resolvedRecurrence);
    }
    internal static string ResolveCreateKey(CreateScheduleRequest request, ArtimationRunScheduleDraft draft)
    {
        if (!draft.Selection.SelectionArtifactId.HasValue) return request.Key;
        if (!string.IsNullOrWhiteSpace(request.Key)) throw InvalidRequest();
        var artifactId = draft.Selection.SelectionArtifactId.Value;
        var keyMaterial = string.Join('\n', draft.Name.Trim().ToUpperInvariant(),
            draft.Selection.AssessmentId?.ToString("N") ?? string.Empty,
            draft.Recurrence.AnchorUtc.ToString("O"), draft.Recurrence.TimeZoneId,
            draft.Recurrence.RecurrenceRule ?? string.Empty, draft.Recurrence.EndsAtUtc?.ToString("O") ?? string.Empty);
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(keyMaterial)))[..16].ToLowerInvariant();
        return $"artifact.{artifactId:N}.{digest}";
    }
    private static ArtimationRunScheduleException InvalidRequest() => new(400, "artimation.schedule.request.invalid",
        "The exact schedule selections or bounded policy inputs are invalid.");
    private static Task WriteAuditAsync(ISecurityAuditWriter writer, ActiveSecurityContext current, ArtimationRunScheduleState state,
        string operation, string permission, CancellationToken token) => writer.WriteAsync(new SecurityAuditWriteRequest(
            "artimation.schedule." + operation.ToLowerInvariant(), SecurityAuditOutcomes.Succeeded, UserId: current.UserId.ToString(),
            TargetOrganizationId: state.TargetOrganizationId, ActorOrganizationId: current.ActorOrganizationId, AccessPath: current.AccessPath.ToString(),
            Designation: current.Designation?.ToString(), AccessGrantId: current.AccessGrantId, Permission: permission,
            Reason: $"ScheduleId={state.Id};VersionId={state.Version.Id};Fingerprint={state.Version.Fingerprint}"), token);
    private static async Task<ActiveSecurityContext> RequireCurrentAsync(ICurrentSecurityContext contexts, Guid target, CancellationToken token)
    {
        var current = await contexts.GetCurrentAsync(token);
        if (current is null || current.TargetOrganizationId != target) throw new UnauthorizedAccessException("The requested Target Organization is not authorized.");
        return current;
    }
    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> action)
    {
        try { return await action(); }
        catch (ArtimationRunScheduleException exception) { return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: exception.StatusCode); }
        catch (ArtimationRunAdmissionException exception) { return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: exception.StatusCode); }
        catch (ArtimationConnectionAuthorityUnavailableException exception) { return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: 503); }
        catch (ArtimationJobTenantException exception) { return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: exception.StatusCode); }
        catch (ArtimationPolicyException exception) { return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: 409); }
        catch (ArtimationValidationException exception) { return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: 400); }
        catch (ArtimationNotFoundException) { return Results.Problem(title: "artimation.schedule.not_found", detail: "The selected schedule or publication was not found in this Target scope.", statusCode: 404); }
        catch (UnauthorizedAccessException exception) { return Results.Problem(detail: exception.Message, statusCode: 403); }
    }
}
