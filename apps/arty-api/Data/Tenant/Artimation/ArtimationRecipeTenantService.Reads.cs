using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationRecipeWorkspaceItem(ArtimationDefinitionState State, string Name,
    string? Description, string? RunnerType, string? ServiceType, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);
public sealed record ArtimationRecipeWorkspacePage(int Skip, int Take, int TotalCount,
    IReadOnlyList<ArtimationRecipeWorkspaceItem> Items);
public sealed record ArtimationRecipeWorkspaceDetail(ArtimationRecipeWorkspaceItem Recipe, ArtimationRecipeDraft? Draft);
public sealed record ArtimationRecipeWorkspaceVersion(PublishedArtimationRecipeDescriptor Version,
    ArtimationRecipeDraft Recipe, DateTime PublishedAtUtc);
public sealed record ArtimationRecipeVersionPage(int Skip, int Take, int TotalCount,
    IReadOnlyList<ArtimationRecipeWorkspaceVersion> Items);
public sealed record ArtimationRecipeDraftValidation(bool Valid, string RecipeFingerprint, string ExecutablePlanFingerprint);

public sealed partial class ArtimationRecipeTenantService
{
    // Authoring reads remain in the direct source owner's tenant. Published
    // consumption in other Targets continues through the established admission path.
    public async Task<ArtimationRecipeWorkspacePage> ListWorkspaceAsync(Guid owner, ArtimationActorContext actor,
        int skip = 0, int take = 25, string? query = null, string? status = null, string sort = "key",
        CancellationToken cancellationToken = default)
    {
        ArtimationGovernanceRules.ValidateDirectOwnerActor(actor, owner);
        RequireWorkspacePage(skip, take);
        query = query?.Trim().ToLowerInvariant();
        status = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        if (query is { Length: > 256 } || status is not (null or "Draft" or "Published" or "Retired") ||
            sort is not ("key" or "updated")) throw WorkspaceInvalid();
        var roots = _db.ArtimationDefinitions.AsNoTracking().Where(x => x.OwnerOrganizationId == owner &&
            (x.SourceType == ArtimationRecipeSourceTypes.Organization || x.SourceType == ArtimationRecipeSourceTypes.Provider));
        if (status is not null) roots = roots.Where(x => x.Status == status);
        if (!string.IsNullOrEmpty(query)) roots = roots.Where(x => x.Key.Contains(query) ||
            _db.ArtimationVersions.Any(v => v.ArtimationDefinitionId == x.Id &&
                v.VersionNumber == x.CurrentPublishedVersionNumber && v.Name.ToLower().Contains(query)));
        var count = await roots.CountAsync(cancellationToken);
        var ordered = sort == "updated" ? roots.OrderByDescending(x => x.UpdatedAtUtc ?? x.CreatedAtUtc).ThenBy(x => x.Id)
            : roots.OrderBy(x => x.Key).ThenBy(x => x.Id);
        var selected = await ordered.Skip(skip).Take(take).ToArrayAsync(cancellationToken);
        var items = new List<ArtimationRecipeWorkspaceItem>(selected.Length);
        foreach (var root in selected) items.Add(await WorkspaceItemAsync(root, cancellationToken));
        return new(skip, take, count, items);
    }

    public async Task<ArtimationRecipeWorkspaceDetail> GetWorkspaceAsync(Guid owner, Guid id,
        ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        var root = await ReadWorkspaceRootAsync(owner, id, actor, cancellationToken);
        return new(await WorkspaceItemAsync(root, cancellationToken), ReadWorkspaceDraft(root));
    }

    public async Task<ArtimationRecipeVersionPage> ListWorkspaceVersionsAsync(Guid owner, Guid id,
        ArtimationActorContext actor, int skip = 0, int take = 25, CancellationToken cancellationToken = default)
    {
        RequireWorkspacePage(skip, take);
        var root = await ReadWorkspaceRootAsync(owner, id, actor, cancellationToken);
        var versions = _db.ArtimationVersions.AsNoTracking().Where(x => x.ArtimationDefinitionId == root.Id);
        var count = await versions.CountAsync(cancellationToken);
        var selected = await versions.OrderByDescending(x => x.VersionNumber).ThenBy(x => x.Id)
            .Skip(skip).Take(take).ToArrayAsync(cancellationToken);
        return new(skip, take, count, selected.Select(x => WorkspaceVersion(root, x)).ToArray());
    }

    public async Task<ArtimationRecipeWorkspaceVersion> GetWorkspaceVersionAsync(Guid owner, Guid id, Guid versionId,
        ArtimationActorContext actor, CancellationToken cancellationToken = default)
    {
        var root = await ReadWorkspaceRootAsync(owner, id, actor, cancellationToken);
        var version = await _db.ArtimationVersions.AsNoTracking().SingleOrDefaultAsync(x =>
            x.ArtimationDefinitionId == root.Id && x.Id == versionId, cancellationToken) ?? throw WorkspaceNotFound();
        return WorkspaceVersion(root, version);
    }

    public async Task<ArtimationRecipeDraftValidation> ValidateWorkspaceDraftAsync(Guid owner, Guid id,
        Guid expectedConcurrencyToken, ArtimationRecipeDraft draft, ArtimationActorContext actor,
        CancellationToken cancellationToken = default)
    {
        var root = await ReadWorkspaceRootAsync(owner, id, actor, cancellationToken);
        EnsureWritable(root); EnsureToken(root.ConcurrencyToken, expectedConcurrencyToken);
        var normalized = ArtimationGovernanceRules.NormalizeRecipeDraft(draft);
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(normalized.SchemaVersion,
            normalized.RecipeJson, normalized.RunnerType, normalized.ServiceType);
        await ValidateScriptReferencesAsync(root, compiled, cancellationToken);
        _ = await ValidateReferenceImagesAsync(root, compiled, cancellationToken);
        return new(true, ArtimationFingerprint.ComputeRecipe(normalized), compiled.Plan.Fingerprint);
    }

    // Private owner checkpoint only. It never creates a published version or execution
    // authority. Publication and explicit validation still compile and prove references.
    public async Task<ArtimationDefinitionState> SaveAuthoringCheckpointAsync(Guid owner, Guid id,
        Guid expectedConcurrencyToken, ArtimationRecipeDraft draft, ArtimationActorContext actor,
        CancellationToken cancellationToken = default)
    {
        _ = await GetWorkspaceAsync(owner, id, actor, cancellationToken);
        var root = await GetDefinitionAsync(id, cancellationToken);
        EnsureWritable(root); EnsureToken(root.ConcurrencyToken, expectedConcurrencyToken);
        var normalized = ArtimationGovernanceRules.NormalizeRecipeDraft(draft);
        root.DraftRecipeJson = JsonSerializer.Serialize(normalized, JsonOptions);
        root.DraftBaseVersionNumber = root.CurrentPublishedVersionNumber;
        root.UpdatedByUserId = actor.UserId; root.UpdatedAtUtc = DateTime.UtcNow;
        root.ConcurrencyToken = Guid.NewGuid();
        AddAudit("artimation.recipe.authoring_checkpoint_saved", root.Id, null, actor,
            new { root.DraftBaseVersionNumber, normalized.SchemaVersion });
        await SaveAsync(cancellationToken);
        return State(root);
    }
    private async Task<ArtimationDefinition> ReadWorkspaceRootAsync(Guid owner, Guid id,
        ArtimationActorContext actor, CancellationToken cancellationToken)
    {
        ArtimationGovernanceRules.ValidateDirectOwnerActor(actor, owner);
        return await _db.ArtimationDefinitions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id &&
            x.OwnerOrganizationId == owner && (x.SourceType == ArtimationRecipeSourceTypes.Organization ||
            x.SourceType == ArtimationRecipeSourceTypes.Provider), cancellationToken) ?? throw WorkspaceNotFound();
    }
    private async Task<ArtimationRecipeWorkspaceItem> WorkspaceItemAsync(ArtimationDefinition root, CancellationToken token)
    {
        var draft = ReadWorkspaceDraft(root);
        var version = root.CurrentPublishedVersionNumber.HasValue
            ? await _db.ArtimationVersions.AsNoTracking().SingleOrDefaultAsync(x => x.ArtimationDefinitionId == root.Id &&
                x.VersionNumber == root.CurrentPublishedVersionNumber, token) ?? throw WorkspaceInvalid()
            : null;
        if (root.Status is not ("Draft" or "Published" or "Retired") || root.ConcurrencyToken == Guid.Empty)
            throw WorkspaceInvalid();
        return new(State(root), draft?.Name ?? version?.Name ?? root.Key, draft?.Description ?? version?.Description,
            draft?.RunnerType ?? version?.RunnerType, draft?.ServiceType ?? version?.ServiceType, root.CreatedAtUtc, root.UpdatedAtUtc);
    }
    private static ArtimationRecipeDraft? ReadWorkspaceDraft(ArtimationDefinition root)
    {
        if (root.DraftRecipeJson is null) return null;
        try { return JsonSerializer.Deserialize<ArtimationRecipeDraft>(root.DraftRecipeJson, JsonOptions) ?? throw WorkspaceInvalid(); }
        catch (JsonException) { throw WorkspaceInvalid(); }
    }
    private static ArtimationRecipeWorkspaceVersion WorkspaceVersion(ArtimationDefinition root, ArtimationVersion version)
    {
        var recipe = new ArtimationRecipeDraft(version.Name, version.Description, version.SchemaVersion, version.RunnerType,
            version.ServiceType, version.RecipeJson, ArtimationGovernanceRules.DeserializeStringArray(version.SupportedCloudEnvironmentsJson),
            ArtimationGovernanceRules.DeserializeStringArray(version.DestinationHostsJson));
        if (version.ArtimationDefinitionId != root.Id || version.VersionNumber < 1 ||
            root.CurrentPublishedVersionNumber is not >= 1 || version.VersionNumber > root.CurrentPublishedVersionNumber || ArtimationFingerprint.ComputeRecipe(recipe) != version.Fingerprint)
            throw WorkspaceInvalid();
        // Historical reads remain available after retirement; this descriptor is
        // not execution authority. Live admission still rejects retired sources.
        return new(Descriptor(root, version), recipe, version.PublishedAtUtc);
    }
    private static void RequireWorkspacePage(int skip, int take)
    { if (skip is < 0 or > 1000000 || take is < 1 or > 100) throw WorkspaceInvalid(); }
    private static ArtimationPolicyException WorkspaceInvalid() => new("artimation.recipe.workspace.invalid", "Recipe workspace request or persisted state is invalid.");
    private static ArtimationNotFoundException WorkspaceNotFound() => new("Recipe was not found in this authorized owner workspace.");
}
