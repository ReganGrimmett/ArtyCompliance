using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
namespace Arty.Api.Data.Tenant.Artimation;
public sealed record ArtimationRecipeTestPlanPreview(Guid RecipeId, Guid DraftConcurrencyToken, string DraftFingerprint,
    string RunnerType, string ServiceType, ArtimationRecipeTestScope Scope);
public sealed partial class ArtimationRecipeTenantService
{
    public async Task<ArtimationRecipeTestPlanPreview> PrepareWorkspaceTestPlanAsync(Guid owner, Guid id,
        Guid expectedToken, string mode, string? nodeId, ArtimationActorContext actor, CancellationToken ct = default)
    {
        var root = await ReadWorkspaceRootAsync(owner, id, actor, ct);
        EnsureWritable(root); EnsureToken(root.ConcurrencyToken, expectedToken);
        var draft = await ReadTestSourceAsync(_db, root, ct);
        var normalized = ArtimationGovernanceRules.NormalizeRecipeDraft(draft);
        var source = ArtimationWorkflowCompiler.CompileForPublication(normalized.SchemaVersion, normalized.RecipeJson, normalized.RunnerType, normalized.ServiceType);
        await ValidateScriptReferencesAsync(root, source, ct);
        _ = await ValidateReferenceImagesAsync(root, source, ct);
        var selected = ArtimationRecipeTestScopeRules.Build(normalized, mode, nodeId);
        // This is a saved-draft planning read. No job, publication, test-success or evidence authority is created.
        return new(root.Id, root.ConcurrencyToken, ArtimationFingerprint.ComputeRecipe(normalized), normalized.RunnerType, normalized.ServiceType, selected.Scope);
    }
    internal static async Task<ArtimationRecipeDraft> ReadTestSourceAsync(TenantDbContext db,
        Arty.Api.Data.Tenant.Entities.ArtimationDefinition root, CancellationToken ct)
    {
        if (ReadWorkspaceDraft(root) is { } draft) return draft;
        if (root.Status == "Retired" || !root.CurrentPublishedVersionNumber.HasValue) throw WorkspaceInvalid();
        var version = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.SingleOrDefaultAsync(
            db.ArtimationVersions.Where(x => x.ArtimationDefinitionId == root.Id && x.VersionNumber == root.CurrentPublishedVersionNumber), ct)
            ?? throw WorkspaceInvalid();
        return WorkspaceVersion(root, version).Recipe;
    }
}
