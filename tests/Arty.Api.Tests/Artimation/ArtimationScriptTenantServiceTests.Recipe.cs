using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationScriptTenantServiceTests
{
    [Theory]
    [InlineData(ArtimationRecipeSourceTypes.Provider)]
    [InlineData(ArtimationRecipeSourceTypes.Organization)]
    public async Task Workspace_validation_checks_exact_governed_script_authority_without_persisting_a_draft(string sourceType)
    {
        await using var db = CreateDb();
        var (setup, script) = await PublishRecipeScriptAsync(db, sourceType);
        var service = new ArtimationRecipeTenantService(db, new DeterministicProtector());
        var owner = setup.Actor.ActorOrganizationId;
        var root = await service.CreateAsync(new("workspace.validation", sourceType, owner, owner, setup.Actor));
        var draft = ScriptRecipe(owner, script.ScriptDefinitionId, script.ScriptVersionId,
            new Dictionary<string, object> { ["TenantId"] = "tenant-value" });
        var audits = await db.ArtimationAuditEvents.CountAsync();
        Assert.True((await service.ValidateWorkspaceDraftAsync(owner, root.Id, root.ConcurrencyToken, draft, setup.Actor)).Valid);
        Assert.Null((await service.GetWorkspaceAsync(owner, root.Id, setup.Actor)).Draft);
        var foreign = ScriptRecipe(Guid.NewGuid(), script.ScriptDefinitionId, script.ScriptVersionId,
            new Dictionary<string, object> { ["TenantId"] = "tenant-value" });
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() =>
            service.ValidateWorkspaceDraftAsync(owner, root.Id, root.ConcurrencyToken, foreign, setup.Actor));
        Assert.Equal("artimation.recipe.script.owner_mismatch", denied.Code);
        Assert.Equal(audits, await db.ArtimationAuditEvents.CountAsync());
        Assert.False(db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData(ArtimationRecipeSourceTypes.Provider, "literal")]
    [InlineData(ArtimationRecipeSourceTypes.Provider, "typed")]
    [InlineData(ArtimationRecipeSourceTypes.Provider, "template")]
    [InlineData(ArtimationRecipeSourceTypes.Organization, "literal")]
    [InlineData(ArtimationRecipeSourceTypes.Organization, "typed")]
    [InlineData(ArtimationRecipeSourceTypes.Organization, "template")]
    public async Task Published_script_recipe_pins_version_and_binds_parameter_values(string sourceType, string mode)
    {
        await using var db = CreateDb();
        var (setup, script) = await PublishRecipeScriptAsync(db, sourceType);
        var service = new ArtimationRecipeTenantService(db, new DeterministicProtector());
        var definition = await service.CreateAsync(new(
            "entra.recipe", sourceType, setup.Actor.ActorOrganizationId,
            setup.Actor.ActorOrganizationId, setup.Actor));
        object value = mode switch
        {
            "typed" => new Dictionary<string, string> { ["$ref"] = "variables.tenant" },
            "template" => "{{variables.tenant}}",
            _ => "tenant-value"
        };
        var draft = ScriptRecipe(setup.Actor.ActorOrganizationId, script.ScriptDefinitionId, script.ScriptVersionId,
            new Dictionary<string, object> { ["TenantId"] = value });
        var saved = await service.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken, draft, setup.Actor));
        var published = await service.PublishAsync(new(definition.Id, saved.ConcurrencyToken, setup.Actor));
        var version = await db.ArtimationVersions.SingleAsync(x => x.Id == published.ArtimationVersionId);
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(version.ExecutablePlanJson!,
            version.ExecutablePlanFingerprint!, version.RunnerType, version.ServiceType);
        var model = ArtimationSchedulingModel.Create(plan);
        var start = DateTime.UtcNow;
        var decision = ArtimationWorkflowScheduler.PlanNext(model, """{"tenant":"tenant-value"}""", [], start, start);
        var action = Assert.Single(decision.Actions);
        var inputs = ArtimationPowerShellActionBindingRules.Parse(action.InputsJson);
        Assert.Equal(script.ScriptVersionId, inputs.ScriptVersionId);
        Assert.Equal(script.ScriptDefinitionId, inputs.ScriptDefinitionId);
        Assert.Equal(script.OwnerOrganizationId, inputs.ScriptOwnerOrganizationId);
        var parameter = Assert.Single(ArtimationPowerShellActionBindingRules.BindParameters(inputs, script.Parameters));
        Assert.Equal("\"tenant-value\"", parameter.ValueJson);
        Assert.DoesNotContain(setup.Draft.Draft.Content, version.RecipeJson);
        Assert.Contains(script.ScriptVersionId.ToString(), version.ExecutablePlanJson);
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("definition")]
    [InlineData("unpublished-version")]
    [InlineData("source-type")]
    [InlineData("source-integrity")]
    [InlineData("retired")]
    [InlineData("parameter-missing")]
    [InlineData("parameter-unknown")]
    [InlineData("parameter-type")]
    [InlineData("protector-unavailable")]
    public async Task Recipe_cannot_save_an_unauthorized_or_invalid_script_reference(string invalid)
    {
        await using var db = CreateDb();
        var (setup, script) = await PublishRecipeScriptAsync(db, ArtimationRecipeSourceTypes.Provider);
        IArtimationScriptContentProtector? protector = invalid switch
        {
            "source-integrity" => new CorruptRecipeSourceProtector(),
            "protector-unavailable" => null,
            _ => new DeterministicProtector()
        };
        var service = new ArtimationRecipeTenantService(db, protector);
        var definition = await service.CreateAsync(new(
            "entra.recipe", invalid == "source-type" ? ArtimationRecipeSourceTypes.Organization : ArtimationRecipeSourceTypes.Provider,
            setup.Actor.ActorOrganizationId, setup.Actor.ActorOrganizationId, setup.Actor));
        if (invalid == "retired")
        {
            var state = await setup.Service.GetAsync(script.ScriptDefinitionId, setup.Actor);
            await setup.Service.RetireAsync(new(script.ScriptDefinitionId, state.ConcurrencyToken, setup.Actor));
        }

        var parameters = new Dictionary<string, object> { ["TenantId"] = "tenant-value" };
        if (invalid == "parameter-missing") parameters.Clear();
        if (invalid == "parameter-unknown") parameters.Add("unknown", true);
        if (invalid == "parameter-type") parameters["TenantId"] = 123;
        var draft = ScriptRecipe(
            invalid == "owner" ? Guid.NewGuid() : script.OwnerOrganizationId,
            invalid == "definition" ? Guid.NewGuid() : script.ScriptDefinitionId,
            invalid == "unpublished-version" ? Guid.NewGuid() : script.ScriptVersionId, parameters);
        var error = await Record.ExceptionAsync(() => service.SaveDraftAsync(
            new(definition.Id, definition.ConcurrencyToken, draft, setup.Actor)));
        Assert.NotNull(error);
        var expectedCode = invalid switch
        {
            "owner" => "artimation.recipe.script.owner_mismatch",
            "source-type" => "artimation.recipe.script.source_mismatch",
            "source-integrity" => "artimation.script.version.integrity_failed",
            "retired" => "artimation.script.runtime.retired",
            "parameter-missing" => "artimation.script.runtime.parameter.required",
            "parameter-unknown" => "artimation.script.runtime.parameter.undeclared",
            "parameter-type" => "artimation.script.runtime.parameter.type_mismatch",
            "protector-unavailable" => "artimation.recipe.script.validation_unavailable",
            _ => null
        };
        if (expectedCode is null)
            Assert.IsType<ArtimationNotFoundException>(error);
        else if (error is ArtimationPolicyException policy)
            Assert.Equal(expectedCode, policy.Code);
        else
            Assert.Equal(expectedCode, Assert.IsType<ArtimationValidationException>(error).Code);
        Assert.Empty(await db.ArtimationVersions.ToArrayAsync());
        Assert.Null((await db.ArtimationDefinitions.SingleAsync()).DraftRecipeJson);
    }

    [Fact]
    public async Task Recipe_publication_rechecks_script_retirement_after_draft_save()
    {
        await using var db = CreateDb();
        var (setup, script) = await PublishRecipeScriptAsync(db, ArtimationRecipeSourceTypes.Provider);
        var service = new ArtimationRecipeTenantService(db, new DeterministicProtector());
        var definition = await service.CreateAsync(new(
            "entra.recipe", ArtimationRecipeSourceTypes.Provider, setup.Actor.ActorOrganizationId,
            setup.Actor.ActorOrganizationId, setup.Actor));
        var saved = await service.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken,
            ScriptRecipe(script.OwnerOrganizationId, script.ScriptDefinitionId, script.ScriptVersionId,
                new Dictionary<string, object> { ["TenantId"] = "tenant-value" }), setup.Actor));
        var state = await setup.Service.GetAsync(script.ScriptDefinitionId, setup.Actor);
        await setup.Service.RetireAsync(new(script.ScriptDefinitionId, state.ConcurrencyToken, setup.Actor));
        await Assert.ThrowsAsync<ArtimationPolicyException>(
            () => service.PublishAsync(new(definition.Id, saved.ConcurrencyToken, setup.Actor)));
        Assert.Empty(await db.ArtimationVersions.ToArrayAsync());
    }

    private static async Task<(SavedSetup, ArtimationScriptPublishedVersionState)> PublishRecipeScriptAsync(
        TenantDbContext db, string sourceType)
    {
        var setup = await CreateSavedAsync(db, sourceType: sourceType);
        var validation = await setup.Service.ValidateDraftAsync(new(
            setup.State.Id, setup.State.ConcurrencyToken, setup.Actor));
        var test = await setup.Service.RecordTestSnapshotAsync(TestCommand(setup, validation.Id));
        var published = await setup.Service.PublishAsync(new(
            setup.State.Id, setup.State.ConcurrencyToken, validation.Id, test.Id, setup.Actor));
        return (setup, published);
    }

    private static ArtimationRecipeDraft ScriptRecipe(Guid owner, Guid definition, Guid version, object parameters) =>
        new("Entra collection", null, ArtimationWorkflowSchemaVersions.Graph, ArtimationRunnerTypes.Windows,
            "microsoft.graph",
            JsonSerializer.Serialize(new
            {
                graphVersion = ArtimationWorkflowSchemaVersions.Graph, entryNodeId = "collect",
                variables = new[] { new { name = "tenant", type = "string", required = true } },
                outputs = Array.Empty<object>(),
                nodes = new[]
                {
                    new
                    {
                        id = "collect", type = "action", actionType = "script.powershell", actionVersion = 1,
                        scriptOwnerOrganizationId = owner, scriptDefinitionId = definition, scriptVersionId = version,
                        parameters, timeoutSeconds = 120
                    }
                }
            }),
            ["Commercial"], ["graph.microsoft.com"]);

    private sealed class CorruptRecipeSourceProtector : IArtimationScriptContentProtector
    {
        public Task<ArtimationProtectedScriptContent> ProtectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId,
            string purpose, string plaintext, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<string> UnprotectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId, string purpose,
            string ciphertext, string keyId, string algorithm, CancellationToken cancellationToken = default) =>
            Task.FromResult("changed source");
    }
}
