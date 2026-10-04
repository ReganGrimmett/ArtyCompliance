using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunAdmissionScriptPermissionTests
{
    [Theory]
    [InlineData(false, P.Script.Execute)]
    [InlineData(false, P.Script.View)]
    [InlineData(true, P.Script.Execute)]
    [InlineData(true, P.Script.View)]
    public async Task Genuine_published_script_action_requires_execute_and_view_before_any_admission_write(
        bool provider, string missingPermission)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(provider);
        var protector = new TestContentProtector();
        var script = await PublishScriptAsync(f, protector, provider);
        var recipes = new ArtimationRecipeTenantService(f.RecipeDb, protector);
        var sourceType = provider ? ArtimationRecipeSourceTypes.Provider : ArtimationRecipeSourceTypes.Organization;
        var definition = await recipes.CreateAsync(new("manual.script", sourceType, f.Owner, f.Owner, f.RecipeActor));
        var graphJson = JsonSerializer.Serialize(new
        {
            graphVersion = ArtimationWorkflowSchemaVersions.Graph, entryNodeId = "collect",
            variables = new[] { new { name = "tenant", type = "string", required = true } },
            outputs = Array.Empty<object>(),
            nodes = new[]
            {
                new
                {
                    id = "collect", type = "action", actionType = "script.powershell", actionVersion = 1,
                    scriptOwnerOrganizationId = f.Owner, scriptDefinitionId = script.ScriptDefinitionId,
                    scriptVersionId = script.ScriptVersionId,
                    parameters = new { TenantId = "{{variables.tenant}}" }, timeoutSeconds = 120
                }
            }
        });
        var draft = new ArtimationRecipeDraft("Governed Script evidence", null, ArtimationWorkflowSchemaVersions.Graph,
            ArtimationRunnerTypes.Windows, "microsoft.graph", graphJson, ["Commercial"], ["graph.microsoft.com"]);
        var savedRecipe = await recipes.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken, draft, f.RecipeActor));
        var recipe = await recipes.PublishAsync(new(definition.Id, savedRecipe.ConcurrencyToken, f.RecipeActor));
        var artifacts = new ArtifactDefinitionTenantService(f.Db);
        var actor = new DefinitionActorContext(f.Current.UserId, f.Owner,
            provider ? "ProviderDelegated" : "DirectMember", provider ? "Consultant" : null,
            provider ? Guid.NewGuid() : null);
        var artifactDefinition = await artifacts.CreateAsync(new(f.Target, "manual.script",
            provider ? ArtifactDefinitionSourceTypes.Provider : ArtifactDefinitionSourceTypes.Customer, f.Owner, actor));
        var publishedBase = await f.Db.Set<ArtifactDefinitionVersion>().AsNoTracking()
            .Include(value => value.FrameworkMappings).Include(value => value.Relationships)
            .SingleAsync(value => value.Id == f.Artifact.VersionId);
        var applicability = await f.Db.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking()
            .SingleAsync(value => value.ArtifactDefinitionVersionId == publishedBase.Id);
        var technologyIds = await f.Db.Set<ArtifactDefinitionTechnologyApplicability>().AsNoTracking()
            .Where(value => value.ArtifactDefinitionVersionId == publishedBase.Id)
            .Select(value => value.InScopeTechnologyDefinitionId).ToArrayAsync();
        var agreementIds = await f.Db.Set<ArtifactDefinitionServiceAgreementApplicability>().AsNoTracking()
            .Where(value => value.ArtifactDefinitionVersionId == publishedBase.Id)
            .Select(value => value.ServiceAgreementDefinitionId).ToArrayAsync();
        var artifactDraft = new ArtifactDefinitionDraft("Script evidence", publishedBase.Description,
            publishedBase.ArtifactType, publishedBase.RequirementLevel, ArtifactCollectionMethods.Automatic,
            publishedBase.CollectionInstructions, publishedBase.ExpectedEvidenceMetadataJson,
            publishedBase.CustomFieldSchemaRegistryId, publishedBase.CustomFieldSchemaVersionNumber,
            recipe.ArtimationDefinitionId, recipe.ArtimationVersionId, publishedBase.EffectiveFromUtc, publishedBase.EffectiveToUtc,
            publishedBase.FrameworkMappings.Select(value => new ArtifactDefinitionFrameworkMappingInput(
                value.FrameworkId, value.FrameworkVersionId, value.LogicalNodeId, value.MappingScope)).ToArray(),
            publishedBase.Relationships.Select(value => new ArtifactDefinitionRelationshipInput(value.RelationshipType,
                value.TargetId, value.ReferenceMode, value.TargetVersionId, value.LogicalNodeId)).ToArray(),
            new ArtifactApplicabilityDraft(applicability.TechnologyMode, technologyIds, applicability.ServiceAgreementMode, agreementIds));
        var savedArtifact = await artifacts.SaveDraftAsync(new(artifactDefinition.Id, artifactDefinition.ConcurrencyToken, artifactDraft, actor));
        var artifact = await artifacts.PublishAsync(new(artifactDefinition.Id, savedArtifact.ConcurrencyToken, actor, f.Target));
        f.Db.ChangeTracker.Clear(); f.RecipeDb.ChangeTracker.Clear();
        var command = f.Command with
        {
            ArtifactDefinitionId = artifact.ArtifactDefinitionId, ArtifactDefinitionVersionId = artifact.VersionId,
            IdempotencyKey = "manual-script-authority",
            InitialVariablesJson = JsonSerializer.Serialize(new { tenant = f.Target })
        };
        var permissions = new HashSet<string>(f.Current.Permissions, StringComparer.Ordinal) { P.Script.Execute, P.Script.View };
        permissions.Remove(missingPermission);
        var denied = f.Current with { Permissions = permissions };
        var auditCount = await f.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, command, denied));
        Assert.Empty(await f.Db.ArtimationExecutionBindings.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationRunAdmissions.ToArrayAsync());
        Assert.Equal(auditCount, await f.Db.ArtimationAuditEvents.CountAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());

        permissions.Add(missingPermission);
        var admitted = await f.Service.AdmitManualAsync(f.Db, f.Target, command, f.Current with { Permissions = permissions });
        Assert.False(admitted.WasReplay);
        var binding = await f.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        var job = await f.Db.ArtimationJobs.AsNoTracking().SingleAsync();
        Assert.Equal(recipe.ArtimationVersionId, binding.ArtimationVersionId);
        Assert.Equal(f.Owner, binding.RecipeOwnerOrganizationId);
        Assert.Equal(f.Target, binding.TargetOrganizationId);
        Assert.Equal(f.Connection.ConnectionVersionId, binding.ConnectionVersionId);
        Assert.Equal(recipe.ExecutablePlanFingerprint, job.ExecutablePlanFingerprint);
        Assert.Contains(script.ScriptVersionId.ToString(), job.ExecutablePlanJson!);
        Assert.DoesNotContain("param([string]$TenantId)", job.ExecutablePlanJson!);
        Assert.Equal(JsonSerializer.Serialize(new { tenant = f.Target }), ArtimationFingerprint.CanonicalizeJson(job.InitialVariablesJson!));
        Assert.Equal(admitted.Job.Id, (await f.Db.ArtimationRunAdmissions.SingleAsync()).JobId);
        Assert.Single(await f.Db.ArtimationAuditEvents.Where(value => value.EventType == "artimation.run.admitted").ToArrayAsync());
        if (provider) Assert.Empty(await f.RecipeDb.ArtimationJobs.ToArrayAsync());
    }

    private static async Task<ArtimationScriptPublishedVersionState> PublishScriptAsync(
        ArtimationManualAdmissionFixture f, IArtimationScriptContentProtector protector, bool provider)
    {
        var scripts = new ArtimationScriptTenantService(f.RecipeDb, protector);
        var definition = await scripts.CreateAsync(new("manual-script",
            provider ? ArtimationRecipeSourceTypes.Provider : ArtimationRecipeSourceTypes.Organization, f.Owner, f.RecipeActor));
        var draft = new ArtimationScriptDraft("Governed evidence export", null, ArtimationScriptRuntimeEngines.PowerShell7,
            "param([string]$TenantId)\n'Test'\n", [new("TenantId", ArtimationScriptParameterValueTypes.String, true)],
            [new("users", ArtimationScriptOutputKinds.File, true, "Entra_Users.csv", "text/csv")], [], ["powershell.core"]);
        var saved = await scripts.SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken, draft, f.RecipeActor));
        var validation = await scripts.ValidateDraftAsync(new(saved.Id, saved.ConcurrencyToken, f.RecipeActor));
        Assert.True(validation.Succeeded);
        var outputBytes = Encoding.UTF8.GetBytes("TenantId\nsynthetic\n");
        var manifest = JsonSerializer.Serialize(new
        {
            outputs = new[] { new { key = "users", kind = "file", fileName = "Entra_Users.csv", contentType = "text/csv",
                bytes = outputBytes.Length, sha256 = Convert.ToHexString(SHA256.HashData(outputBytes)).ToLowerInvariant() } }
        });
        var runnerHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("synthetic-governed-runner-build"))).ToLowerInvariant();
        var snapshot = await scripts.RecordTestSnapshotAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id,
            Guid.NewGuid(), f.Target, f.Connection.ConnectionId, f.Connection.ConnectionVersionId, f.Connection.Fingerprint,
            Guid.NewGuid(), ArtimationRunnerTypes.Windows, "1.0.0", runnerHash, ArtimationScriptRuntimeEngines.PowerShell7,
            true, manifest, null, f.RecipeActor));
        return await scripts.PublishAsync(new(saved.Id, saved.ConcurrencyToken, validation.Id, snapshot.Id, f.RecipeActor));
    }

    private sealed class TestContentProtector : IArtimationScriptContentProtector
    {
        public Task<ArtimationProtectedScriptContent> ProtectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId,
            string purpose, string plaintext, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ArtimationProtectedScriptContent(Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintext)),
                "manual-test-key", ArtimationScriptContentProtectionAlgorithms.Aes256Gcm));

        public Task<string> UnprotectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId, string purpose,
            string ciphertext, string keyId, string algorithm, CancellationToken cancellationToken = default) =>
            Task.FromResult(Encoding.UTF8.GetString(Convert.FromBase64String(ciphertext)));
    }
}