using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

// Presentation checkpoint only. It never supplies execution, Connection or evidence authority.
[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtifactAutomationUiDraft(Guid? RecipeId, int WizardStep);
public sealed record ArtifactAutomationExperience(Guid TargetOrganizationId, Guid ArtifactId,
    Guid? ConcurrencyToken, ArtifactAutomationUiDraft Draft);
public sealed record ArtifactAutomationInventoryItem(Guid ArtifactId, string ArtifactName, Guid TargetOrganizationId, Guid? RecipeId, Guid? RecipeVersionId, string State, string? ScheduleExpression)
{
    public string? RecipeName { get; init; }
    public int? RecipeVersionNumber { get; init; }
    public int ScheduleCount { get; init; }
    public int ActiveScheduleCount { get; init; }
    public ArtifactAutomationNextSchedule? NextSchedule { get; init; }
    public int? ActiveRunCount { get; init; }
    public ArtifactAutomationInventoryRun? LatestRun { get; init; }
    public ArtifactAutomationEvidenceSnapshot? LatestEvidence { get; init; }
    public string? EvidenceFreshnessState { get; init; }
}
public sealed record ArtifactAutomationInventoryRun(Guid Id, string State, string RunnerType, int AttemptCount,
    DateTime QueuedAtUtc, DateTime? StartedAtUtc, DateTime? CompletedAtUtc, bool CancellationRequested);
public sealed partial class ArtifactAutomationExperienceTenantService(TenantDbContext db)
{
    private const string CheckpointKey = "artifactAutomationUi";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task<ArtimationWorkspacePage<ArtifactAutomationInventoryItem>> InventoryAsync(Guid target, ActiveSecurityContext current,
        int skip = 0, int take = 25, string? query = null, CancellationToken ct = default)
    {
        Require(current, target, false);
        if (skip is < 0 or > 1000000 || take is < 1 or > 100 || query is { Length: > 256 }) throw Invalid();
        var configured = db.OrganizationArtifactConfigurations.AsNoTracking().Where(x => x.TargetOrganizationId == target);
        if (db.Database.IsNpgsql()) configured = configured.Where(x => x.ArtimationVersionId.HasValue ||
            (EF.Functions.JsonExists(x.AutomationConfigurationJson, CheckpointKey) &&
             !EF.Functions.JsonContains(x.AutomationConfigurationJson, "{\"artifactAutomationUi\":{\"recipeId\":null}}")));
        else configured = configured.Where(x => x.ArtimationVersionId.HasValue ||
            (x.AutomationConfigurationJson.Contains("\"artifactAutomationUi\"") && !x.AutomationConfigurationJson.Contains("\"recipeId\":null")));
        var rows = from artifact in db.Artifacts.AsNoTracking()
                   join config in configured on artifact.Id equals config.ArtifactId
                   where artifact.OwnerOrganizationId == target && artifact.OwnershipKind == "Organization" &&
                         !artifact.IsDeleted && !artifact.IsArchived && artifact.CollectionMethod == "Automatic"
                   select new { Artifact = artifact, Configuration = config };
        query = query?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(query)) rows = rows.Where(x => x.Artifact.Name.ToLower().Contains(query));
        var count = await rows.CountAsync(ct);
        var page = await rows.OrderBy(x => x.Artifact.Name).ThenBy(x => x.Artifact.Id).Skip(skip).Take(take).ToArrayAsync(ct);
        var items = page.Select(x => new ArtifactAutomationInventoryItem(x.Artifact.Id, x.Artifact.Name, target,
            x.Configuration.ArtimationVersionId.HasValue ? x.Configuration.ArtimationDefinitionId : ReadDraft(x.Configuration.AutomationConfigurationJson).RecipeId,
            x.Configuration.ArtimationVersionId, x.Configuration.ArtimationVersionId.HasValue ? "Published binding" : "Draft", null)).ToArray();
        return new(skip, take, count, await EnrichInventoryAsync(target, items, current, ct));
    }
    public async Task<IReadOnlyList<ArtifactAutomationInventoryItem>> ContextsAsync(Guid target, Guid referenceId, bool recipe,
        ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, false);
        if (referenceId == Guid.Empty) throw Invalid();
        var artifacts = db.Artifacts.AsNoTracking().Where(x => x.OwnerOrganizationId == target && x.OwnershipKind == "Organization" &&
            !x.IsDeleted && x.CollectionMethod == "Automatic");
        if (!recipe) artifacts = artifacts.Where(x => x.ArtifactDefinitionId == referenceId);
        var configs = db.OrganizationArtifactConfigurations.AsNoTracking().Where(x => x.TargetOrganizationId == target);
        if (recipe)
        {
            var fragment = JsonSerializer.Serialize(new { artifactAutomationUi = new { recipeId = referenceId } }, Json);
            configs = db.Database.IsNpgsql() ? configs.Where(x => x.ArtimationDefinitionId == referenceId || EF.Functions.JsonContains(x.AutomationConfigurationJson, fragment))
                : configs.Where(x => x.ArtimationDefinitionId == referenceId || (x.AutomationConfigurationJson.Contains(CheckpointKey) && x.AutomationConfigurationJson.Contains(referenceId.ToString())));
        }
        var rows = await (from artifact in artifacts join config in configs on artifact.Id equals config.ArtifactId
            orderby artifact.Name, artifact.Id select new { Artifact = artifact, Configuration = config }).Take(100).ToArrayAsync(ct);
        return rows.Where(x => !recipe || x.Configuration.ArtimationDefinitionId == referenceId || ReadDraft(x.Configuration.AutomationConfigurationJson).RecipeId == referenceId)
            .Select(x => new ArtifactAutomationInventoryItem(x.Artifact.Id, x.Artifact.Name, target,
                ReadDraft(x.Configuration.AutomationConfigurationJson).RecipeId ?? x.Configuration.ArtimationDefinitionId,
                x.Configuration.ArtimationVersionId, x.Configuration.ArtimationVersionId.HasValue ? "Published binding" : "Draft", x.Configuration.ScheduleExpression)).ToArray();
    }
    public async Task<ArtifactAutomationExperience> ReadAsync(Guid target, Guid id, ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, false);
        await ArtifactAsync(target, id, ct);
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ArtifactId == id && x.TargetOrganizationId == target, ct);
        var draft = config is null ? new(null, 0) : ReadDraft(config.AutomationConfigurationJson);
        // Shared/Provider recipes are inspected only through their existing authorized immutable APIs.
        if (draft.RecipeId.HasValue && !await db.ArtimationDefinitions.AsNoTracking().AnyAsync(x =>
            x.Id == draft.RecipeId && x.OwnerOrganizationId == target && x.SourceType == "Organization", ct))
            throw Invalid();
        return new(target, id, config?.ConcurrencyToken, draft);
    }
    public async Task<ArtifactAutomationExperience> SaveAsync(Guid target, Guid id, Guid artifactToken,
        Guid? expectedToken, ArtifactAutomationUiDraft draft, ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, true);
        var artifact = await ArtifactAsync(target, id, ct);
        if (artifact.IsArchived || artifact.IsDeleted || artifact.PublicationState == OrganizationArtifactPublicationStates.PendingApproval || artifact.ConcurrencyToken != artifactToken) throw Conflict();
        if (draft is null || draft.WizardStep is < 0 or > 3 || draft.RecipeId == Guid.Empty) throw Invalid();
        if (draft.RecipeId.HasValue && !await db.ArtimationDefinitions.AsNoTracking().AnyAsync(x =>
            x.Id == draft.RecipeId && x.OwnerOrganizationId == target && x.SourceType == "Organization" && x.Status != "Retired", ct))
            throw Invalid();
        var config = await db.OrganizationArtifactConfigurations.SingleOrDefaultAsync(x => x.ArtifactId == id && x.TargetOrganizationId == target, ct);
        if (config is null)
        {
            if (expectedToken.HasValue) throw Conflict();
            config = new() { ArtifactId = id, TargetOrganizationId = target, CreatedByUserId = current.UserId,
                ActorOrganizationId = current.ActorOrganizationId, AccessPath = current.AccessPath.ToString(), CreatedAtUtc = DateTime.UtcNow };
            db.OrganizationArtifactConfigurations.Add(config);
        }
        else if (config.ConcurrencyToken != expectedToken) throw Conflict();
        var root = JsonNode.Parse(config.AutomationConfigurationJson) as JsonObject ?? throw Invalid();
        root[CheckpointKey] = JsonSerializer.SerializeToNode(draft, Json);
        config.AutomationConfigurationJson = root.ToJsonString();
        config.ConcurrencyToken = Guid.NewGuid(); config.UpdatedAtUtc = DateTime.UtcNow;
        db.ArtimationAuditEvents.Add(new() { EventType = "artimation.artifact_ui.checkpointed", UserId = current.UserId,
            ActorOrganizationId = current.ActorOrganizationId!.Value, TargetOrganizationId = target, AccessPath = current.AccessPath.ToString(),
            MetadataJson = JsonSerializer.Serialize(new { artifactId = id, recipeId = draft.RecipeId, wizardStep = draft.WizardStep }, Json),
            OccurredAtUtc = DateTime.UtcNow });
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw Conflict(); }
        return new(target, id, config.ConcurrencyToken, draft);
    }
    public async Task<ArtifactAutomationExperience> CreateRecipeAsync(Guid target, Guid id, Guid artifactToken,
        Guid? expectedToken, ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, true);
        var artifact = await ArtifactAsync(target, id, ct);
        if (artifact.IsArchived || artifact.PublicationState == OrganizationArtifactPublicationStates.PendingApproval || artifact.ConcurrencyToken != artifactToken) throw Conflict();
        var key = "artifact." + id.ToString("N");
        var existing = await db.ArtimationDefinitions.AsNoTracking().SingleOrDefaultAsync(x => x.Key == key && x.OwnerOrganizationId == target, ct);
        if (existing is not null)
        {
            var checkpoint = await ReadAsync(target, id, current, ct);
            if (checkpoint.Draft.RecipeId == existing.Id) return checkpoint;
            throw Conflict();
        }
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.ArtifactId == id && x.TargetOrganizationId == target, ct);
        if ((config is null && expectedToken.HasValue) || (config is not null && config.ConcurrencyToken != expectedToken)) throw Conflict();
        // Existing Artifact and authoring checkpoint are committed atomically with the lower-level Recipe.
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        var actor = ArtimationRecipeWorkspaceAuthority.RequireOwner(current, target, P.Automation.Edit);
        var recipe = await new ArtimationRecipeTenantService(db).CreateAsync(new(key, "Organization", target, target, actor), ct);
        var result = await SaveAsync(target, id, artifactToken, expectedToken, new(recipe.Id, 0), current, ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return result;
    }
    private async Task<Artifact> ArtifactAsync(Guid target, Guid id, CancellationToken ct) =>
        await db.Artifacts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.OwnerOrganizationId == target &&
            x.OwnershipKind == "Organization" && !x.IsDeleted && x.CollectionMethod == "Automatic", ct)
        ?? throw new ArtimationNotFoundException("Automatic Artifact was not found in the authorized Target.");
    private static ArtifactAutomationUiDraft ReadDraft(string json)
    {
        var root = JsonNode.Parse(json) as JsonObject ?? throw Invalid();
        var draft = root[CheckpointKey]?.Deserialize<ArtifactAutomationUiDraft>(Json) ?? new(null, 0);
        if (draft is null || draft.WizardStep is < 0 or > 3 || draft.RecipeId == Guid.Empty) throw Invalid();
        return draft;
    }
    private static void Require(ActiveSecurityContext current, Guid target, bool write)
    {
        ArtimationWorkspaceAuthority.Require(current, target, write ? P.Automation.Edit : P.Automation.View);
        if (!current.HasPermission(ArtyPermissions.Artifact.View) || current.AssessmentId.HasValue) throw new UnauthorizedAccessException();
        if (write)
        {
            ArtimationRecipeWorkspaceAuthority.RequireOwner(current, target, P.Automation.Edit);
            if (!current.HasPermission(ArtyPermissions.Artifact.Upload)) throw new UnauthorizedAccessException();
        }
    }
    private static ArtimationPolicyException Invalid() => new("artimation.artifact_ui.invalid", "Invalid contextual authoring checkpoint.");
    private static ArtimationPolicyException Conflict() => new("artimation.artifact_ui.conflict", "Reload the changed Artifact configuration before saving.");
}