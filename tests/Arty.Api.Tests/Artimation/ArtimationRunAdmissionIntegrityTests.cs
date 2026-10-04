using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunAdmissionIntegrityTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData("name")]
    [InlineData("description")]
    [InlineData("recipe")]
    [InlineData("clouds")]
    [InlineData("hosts")]
    public async Task Newly_imported_recipe_with_a_stale_full_publication_hash_cannot_admit(string field)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var recipe = await SeedRecipeAsync(f, (_, version) =>
        {
            switch (field)
            {
                case "name": version.Name = "Different governed publication"; break;
                case "description": version.Description = "Different publication description"; break;
                case "recipe": version.RecipeJson = """{"steps":[{"kind":"Screenshot","selector":"#different"}]}"""; break;
                case "clouds": version.SupportedCloudEnvironmentsJson = """["GCC"]"""; break;
                case "hosts": version.DestinationHostsJson = """["example.com"]"""; break;
            }
        });
        var artifact = await SeedArtifactAsync(f, recipe.ArtimationDefinitionId, recipe.Id);
        await AssertDeniedBeforeStagingAsync(f, Command(f, artifact), "artimation.run.recipe.invalid");
    }

    [Fact]
    public async Task Self_consistent_compiled_plan_from_a_different_recipe_cannot_replace_the_sealed_publication()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var recipe = await SeedRecipeAsync(f, (_, version) =>
        {
            var other = ArtimationWorkflowCompiler.CompileForPublication(1,
                """{"steps":[{"kind":"Screenshot","selector":"#different-plan"}]}""",
                version.RunnerType, version.ServiceType).Plan;
            version.ExecutablePlanSchemaVersion = other.PlanSchemaVersion;
            version.ExecutablePlanJson = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(other, Json));
            version.ExecutablePlanFingerprint = other.Fingerprint;
            version.WorkflowCompatibilityMode = other.CompatibilityMode;
        });
        // The plan is valid on its own; admission must tie it to the complete immutable Recipe.
        var descriptor = await new ArtimationRecipeTenantService(f.RecipeDb).GetPublishedDescriptorAsync(
            recipe.ArtimationDefinitionId, recipe.Id);
        Assert.Equal(recipe.ExecutablePlanFingerprint, descriptor.ExecutablePlanFingerprint);
        var artifact = await SeedArtifactAsync(f, recipe.ArtimationDefinitionId, recipe.Id);
        await AssertDeniedBeforeStagingAsync(f, Command(f, artifact), "artimation.run.recipe.invalid");
    }

    [Theory]
    [InlineData("name")]
    [InlineData("metadata")]
    [InlineData("mapping")]
    [InlineData("relationship")]
    [InlineData("technology-mode")]
    [InlineData("agreement-mode")]
    [InlineData("technology-association")]
    [InlineData("agreement-association")]
    [InlineData("missing-rule")]
    public async Task Newly_imported_artifact_disagreement_in_complete_publication_or_applicability_cannot_admit(string field)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var artifact = await SeedArtifactAsync(f, f.Recipe.ArtimationDefinitionId, f.Recipe.ArtimationVersionId,
            mutation: (_, version, rule, technologies, agreements) =>
            {
                switch (field)
                {
                    case "name": version.Name = "Different evidence publication"; break;
                    case "metadata": version.ExpectedEvidenceMetadataJson = """{"requiredFormat":"changed"}"""; break;
                    case "mapping": version.FrameworkMappings.Single().LogicalNodeId = Guid.NewGuid(); break;
                    case "relationship":
                        version.Relationships.Add(new() { ArtifactDefinitionVersionId = version.Id,
                            RelationshipType = ArtifactDefinitionRelationshipTypes.Technology,
                            TargetId = Guid.NewGuid(), ReferenceMode = ArtifactReferenceModes.Live });
                        break;
                    case "technology-mode": rule.TechnologyMode = ArtifactApplicabilityModes.Restricted; break;
                    case "agreement-mode": rule.ServiceAgreementMode = ArtifactApplicabilityModes.Restricted; break;
                    case "technology-association":
                        technologies.Add(new() { ArtifactDefinitionVersionId = version.Id,
                            InScopeTechnologyDefinitionId = Guid.NewGuid() });
                        break;
                    case "agreement-association":
                        agreements.Add(new() { ArtifactDefinitionVersionId = version.Id,
                            ServiceAgreementDefinitionId = Guid.NewGuid() });
                        break;
                }
            }, omitRule: field == "missing-rule");
        await AssertDeniedBeforeStagingAsync(f, Command(f, artifact), "artimation.run.artifact.invalid");
    }

    [Fact]
    public async Task Provider_recipe_in_the_canonical_owner_database_still_requires_the_exact_persisted_owner()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(provider: true);
        var recipe = await SeedRecipeAsync(f, (definition, _) => definition.OwnerOrganizationId = Guid.NewGuid());
        var artifact = await SeedArtifactAsync(f, recipe.ArtimationDefinitionId, recipe.Id);
        await AssertDeniedBeforeStagingAsync(f, Command(f, artifact), "artimation.run.recipe.invalid");
        Assert.Equal(new[] { f.Owner }, f.RecipeScopeTargets);
        Assert.Empty(f.RecipeDb.ArtimationJobs); Assert.Empty(f.RecipeDb.ArtimationRunAdmissions);
    }

    [Theory]
    [InlineData("artifact", "artimation.run.artifact.invalid")]
    [InlineData("recipe", "artimation.run.recipe.invalid")]
    public async Task Unknown_persisted_publication_lifecycle_is_not_an_admission_state(string publication, string code)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var recipe = await SeedRecipeAsync(f, (definition, _) =>
        {
            if (publication == "recipe") definition.Status = "Unrecognized";
        });
        var artifact = await SeedArtifactAsync(f, recipe.ArtimationDefinitionId, recipe.Id,
            mutation: (definition, _, _, _, _) =>
            {
                if (publication == "artifact") definition.Status = "Unrecognized";
            });
        await AssertDeniedBeforeStagingAsync(f, Command(f, artifact), code);
    }

    [Theory]
    [InlineData(ArtifactDefinitionSourceTypes.Arty)]
    [InlineData(ArtifactDefinitionSourceTypes.Framework)]
    public async Task Trusted_target_local_system_publication_admits_exact_system_recipe_without_an_owner_context_switch(string source)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var recipe = await SeedRecipeAsync(f, system: true);
        var artifact = await SeedArtifactAsync(f, recipe.ArtimationDefinitionId, recipe.Id, source: source);
        var result = await f.Service.AdmitManualAsync(f.Db, f.Target, Command(f, artifact), f.Current);
        var binding = await f.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        var receipt = await f.Db.ArtimationRunAdmissions.AsNoTracking().SingleAsync();
        var job = await f.Db.ArtimationJobs.AsNoTracking().SingleAsync();
        Assert.False(result.WasReplay);
        Assert.Equal(f.Target, result.Job.TargetOrganizationId); Assert.Equal(f.Target, binding.TargetOrganizationId);
        Assert.Equal(artifact.ArtifactDefinitionId, binding.ArtifactDefinitionId);
        Assert.Equal(artifact.Id, binding.ArtifactDefinitionVersionId);
        Assert.Equal(recipe.ArtimationDefinitionId, binding.ArtimationDefinitionId);
        Assert.Equal(recipe.Id, binding.ArtimationVersionId);
        Assert.Equal(recipe.Fingerprint, binding.RecipeFingerprint);
        Assert.Equal(recipe.ExecutablePlanFingerprint, job.ExecutablePlanFingerprint);
        Assert.Equal(ArtimationRecipeSourceTypes.Arty, binding.RecipeSourceType); Assert.Null(binding.RecipeOwnerOrganizationId);
        Assert.Equal(ArtimationRecipeSourceTypes.Arty, receipt.RecipeSourceType); Assert.Null(receipt.RecipeOwnerOrganizationId);
        Assert.Equal(f.Connection.ConnectionId, binding.ConnectionId);
        Assert.Equal(f.Connection.ConnectionVersionId, binding.ConnectionVersionId);
        Assert.Equal(f.Connection.Fingerprint, binding.ConnectionFingerprint);
        Assert.Empty(f.RecipeScopeTargets); Assert.Single(f.Db.ArtimationJobs); Assert.Single(f.Db.ArtimationRunAdmissions);
        Assert.Single(await f.Db.ArtimationAuditEvents.Where(value => value.EventType == "artimation.run.admitted").ToArrayAsync());
    }

    [Fact]
    public async Task Restricted_applicability_with_real_catalog_references_roundtrips_the_complete_publication_seal()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var artifact = await SeedArtifactAsync(f, f.Recipe.ArtimationDefinitionId, f.Recipe.ArtimationVersionId, restricted: true);
        var result = await f.Service.AdmitManualAsync(f.Db, f.Target, Command(f, artifact), f.Current);
        await using var independent = f.Source.Open();
        var binding = await independent.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        var rule = await independent.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking()
            .SingleAsync(value => value.ArtifactDefinitionVersionId == artifact.Id);
        var technology = await independent.Set<ArtifactDefinitionTechnologyApplicability>().AsNoTracking()
            .SingleAsync(value => value.ArtifactDefinitionVersionId == artifact.Id);
        var agreement = await independent.Set<ArtifactDefinitionServiceAgreementApplicability>().AsNoTracking()
            .SingleAsync(value => value.ArtifactDefinitionVersionId == artifact.Id);
        var technologyCatalog = await independent.Set<InScopeTechnologyDefinition>().AsNoTracking()
            .SingleAsync(value => value.Id == technology.InScopeTechnologyDefinitionId);
        var agreementCatalog = await independent.Set<ServiceAgreementDefinition>().AsNoTracking()
            .SingleAsync(value => value.Id == agreement.ServiceAgreementDefinitionId);
        Assert.False(result.WasReplay);
        Assert.Equal(ArtifactApplicabilityModes.Restricted, rule.TechnologyMode);
        Assert.Equal(ArtifactApplicabilityModes.Restricted, rule.ServiceAgreementMode);
        Assert.Equal(f.Target, technologyCatalog.TargetOrganizationId);
        Assert.Equal(f.Target, agreementCatalog.TargetOrganizationId);
        Assert.True(technologyCatalog.IsEnabled); Assert.True(agreementCatalog.IsEnabled);
        Assert.Equal(artifact.Id, binding.ArtifactDefinitionVersionId);
        Assert.Equal(artifact.Fingerprint, binding.ArtifactDefinitionFingerprint);
        Assert.Equal(result.Job.Id, (await independent.ArtimationRunAdmissions.AsNoTracking().SingleAsync()).JobId);
        Assert.Single(independent.ArtimationJobs);
        Assert.Single(await independent.ArtimationAuditEvents.Where(value => value.EventType == "artimation.run.admitted").ToArrayAsync());
    }

    private static AdmitManualArtimationRunCommand Command(ArtimationManualAdmissionFixture f,
        ArtifactDefinitionVersion artifact) => f.Command with
    {
        ArtifactDefinitionId = artifact.ArtifactDefinitionId, ArtifactDefinitionVersionId = artifact.Id
    };

    private static async Task AssertDeniedBeforeStagingAsync(ArtimationManualAdmissionFixture f,
        AdmitManualArtimationRunCommand command, string code)
    {
        var auditCount = await f.Db.ArtimationAuditEvents.CountAsync();
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            f.Service.AdmitManualAsync(f.Db, f.Target, command, f.Current));
        Assert.Equal(409, failure.StatusCode); Assert.Equal(code, failure.Code);
        await using var independent = f.Source.Open();
        Assert.Empty(independent.ArtimationRunAdmissions);
        Assert.Empty(independent.ArtimationExecutionBindings); Assert.Empty(independent.ArtimationJobs);
        Assert.Equal(auditCount, await independent.ArtimationAuditEvents.CountAsync());
        Assert.DoesNotContain(await independent.ArtimationAuditEvents.ToListAsync(),
            value => value.EventType == "artimation.run.admitted");
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    // Trusted import seeds are Added before their first Save. Existing immutable publications are never modified.
    private static async Task<ArtimationVersion> SeedRecipeAsync(ArtimationManualAdmissionFixture f,
        Action<ArtimationDefinition, ArtimationVersion>? mutation = null, bool system = false)
    {
        var draft = ArtimationGovernanceRules.NormalizeRecipeDraft(f.RecipeDraft);
        var plan = ArtimationWorkflowCompiler.CompileForPublication(draft.SchemaVersion, draft.RecipeJson,
            draft.RunnerType, draft.ServiceType).Plan;
        var definition = new ArtimationDefinition
        {
            Key = "manual.integrity." + Guid.NewGuid().ToString("N"),
            SourceType = system ? ArtimationRecipeSourceTypes.Arty : f.Recipe.SourceType,
            OwnerOrganizationId = system ? null : f.Owner,
            Status = ArtimationLifecycleStatuses.Published, CurrentPublishedVersionNumber = 1,
            CreatedByUserId = f.Current.UserId
        };
        var version = new ArtimationVersion
        {
            ArtimationDefinitionId = definition.Id, VersionNumber = 1, Definition = definition,
            Name = draft.Name, Description = draft.Description, SchemaVersion = draft.SchemaVersion,
            RunnerType = draft.RunnerType, ServiceType = draft.ServiceType, RecipeJson = draft.RecipeJson,
            ExecutablePlanSchemaVersion = plan.PlanSchemaVersion,
            ExecutablePlanJson = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(plan, Json)),
            ExecutablePlanFingerprint = plan.Fingerprint, WorkflowCompatibilityMode = plan.CompatibilityMode,
            SupportedCloudEnvironmentsJson = JsonSerializer.Serialize(draft.SupportedCloudEnvironments, Json),
            DestinationHostsJson = JsonSerializer.Serialize(draft.DestinationHosts, Json),
            Fingerprint = ArtimationFingerprint.ComputeRecipe(draft), PublishedByUserId = f.Current.UserId
        };
        mutation?.Invoke(definition, version);
        var db = system ? f.Db : f.RecipeDb;
        db.ArtimationDefinitions.Add(definition); db.ArtimationVersions.Add(version);
        Assert.Equal(EntityState.Added, db.Entry(version).State);
        await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        return version;
    }

    private static async Task<ArtifactDefinitionVersion> SeedArtifactAsync(ArtimationManualAdmissionFixture f,
        Guid recipeDefinitionId, Guid recipeVersionId,
        Action<ArtifactDefinition, ArtifactDefinitionVersion, ArtifactDefinitionApplicabilityRule,
            List<ArtifactDefinitionTechnologyApplicability>, List<ArtifactDefinitionServiceAgreementApplicability>>? mutation = null,
        bool omitRule = false, string? source = null, bool restricted = false)
    {
        var original = await f.Db.Set<ArtifactDefinitionVersion>().AsNoTracking()
            .Include(value => value.Definition).Include(value => value.FrameworkMappings).Include(value => value.Relationships)
            .SingleAsync(value => value.Id == f.Artifact.VersionId);
        var definition = new ArtifactDefinition
        {
            Key = "manual.integrity." + Guid.NewGuid().ToString("N"),
            SourceType = source ?? original.Definition.SourceType,
            SourceOrganizationId = source is ArtifactDefinitionSourceTypes.Arty or ArtifactDefinitionSourceTypes.Framework
                ? null : original.Definition.SourceOrganizationId,
            Status = "Published", CurrentPublishedVersionNumber = 1, CreatedByUserId = f.Current.UserId
        };
        var version = new ArtifactDefinitionVersion
        {
            ArtifactDefinitionId = definition.Id, Definition = definition, VersionNumber = 1,
            Name = original.Name, Description = original.Description, ArtifactType = original.ArtifactType,
            RequirementLevel = original.RequirementLevel, CollectionMethod = original.CollectionMethod,
            CollectionInstructions = original.CollectionInstructions, ExpectedEvidenceMetadataJson = original.ExpectedEvidenceMetadataJson,
            CustomFieldSchemaRegistryId = original.CustomFieldSchemaRegistryId,
            CustomFieldSchemaVersionNumber = original.CustomFieldSchemaVersionNumber,
            ArtimationDefinitionId = recipeDefinitionId, ArtimationVersionId = recipeVersionId,
            EffectiveFromUtc = original.EffectiveFromUtc, EffectiveToUtc = original.EffectiveToUtc, PublishedByUserId = f.Current.UserId
        };
        foreach (var mapping in original.FrameworkMappings)
            version.FrameworkMappings.Add(new() { ArtifactDefinitionVersionId = version.Id, FrameworkId = mapping.FrameworkId,
                FrameworkVersionId = mapping.FrameworkVersionId, LogicalNodeId = mapping.LogicalNodeId, MappingScope = mapping.MappingScope });
        foreach (var relationship in original.Relationships)
            version.Relationships.Add(new() { ArtifactDefinitionVersionId = version.Id, RelationshipType = relationship.RelationshipType,
                TargetId = relationship.TargetId, ReferenceMode = relationship.ReferenceMode,
                TargetVersionId = relationship.TargetVersionId, LogicalNodeId = relationship.LogicalNodeId });
        var originalRule = await f.Db.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking()
            .SingleAsync(value => value.ArtifactDefinitionVersionId == original.Id);
        var rule = new ArtifactDefinitionApplicabilityRule { ArtifactDefinitionVersionId = version.Id,
            TechnologyMode = originalRule.TechnologyMode, ServiceAgreementMode = originalRule.ServiceAgreementMode };
        var technologies = new List<ArtifactDefinitionTechnologyApplicability>();
        foreach (var association in await f.Db.Set<ArtifactDefinitionTechnologyApplicability>().AsNoTracking()
            .Where(value => value.ArtifactDefinitionVersionId == original.Id).ToListAsync())
            technologies.Add(new() { ArtifactDefinitionVersionId = version.Id,
                InScopeTechnologyDefinitionId = association.InScopeTechnologyDefinitionId });
        var agreements = new List<ArtifactDefinitionServiceAgreementApplicability>();
        foreach (var association in await f.Db.Set<ArtifactDefinitionServiceAgreementApplicability>().AsNoTracking()
            .Where(value => value.ArtifactDefinitionVersionId == original.Id).ToListAsync())
            agreements.Add(new() { ArtifactDefinitionVersionId = version.Id,
                ServiceAgreementDefinitionId = association.ServiceAgreementDefinitionId });
        if (restricted)
        {
            var technologyCatalog = new InScopeTechnologyDefinition
            {
                StableKey = "manual-restricted-technology", Name = "Governed identity technology",
                TargetOrganizationId = f.Target, OwnerOrganizationId = f.Target, CreatedByUserId = f.Current.UserId
            };
            var agreementCatalog = new ServiceAgreementDefinition
            {
                StableKey = "manual-restricted-agreement", Name = "Governed evidence collection agreement",
                TargetOrganizationId = f.Target, OwnerOrganizationId = f.Target, CreatedByUserId = f.Current.UserId
            };
            f.Db.Set<InScopeTechnologyDefinition>().Add(technologyCatalog);
            f.Db.Set<ServiceAgreementDefinition>().Add(agreementCatalog);
            rule.TechnologyMode = ArtifactApplicabilityModes.Restricted;
            rule.ServiceAgreementMode = ArtifactApplicabilityModes.Restricted;
            technologies.Add(new() { ArtifactDefinitionVersionId = version.Id,
                InScopeTechnologyDefinitionId = technologyCatalog.Id });
            agreements.Add(new() { ArtifactDefinitionVersionId = version.Id,
                ServiceAgreementDefinitionId = agreementCatalog.Id });
        }
        var draft = new ArtifactDefinitionDraft(version.Name, version.Description, version.ArtifactType,
            version.RequirementLevel, version.CollectionMethod, version.CollectionInstructions, version.ExpectedEvidenceMetadataJson,
            version.CustomFieldSchemaRegistryId, version.CustomFieldSchemaVersionNumber, recipeDefinitionId, recipeVersionId,
            version.EffectiveFromUtc, version.EffectiveToUtc,
            version.FrameworkMappings.Select(value => new ArtifactDefinitionFrameworkMappingInput(value.FrameworkId,
                value.FrameworkVersionId, value.LogicalNodeId, value.MappingScope)).ToArray(),
            version.Relationships.Select(value => new ArtifactDefinitionRelationshipInput(value.RelationshipType,
                value.TargetId, value.ReferenceMode, value.TargetVersionId, value.LogicalNodeId)).ToArray(),
            new ArtifactApplicabilityDraft(rule.TechnologyMode,
                technologies.Select(value => value.InScopeTechnologyDefinitionId).ToArray(), rule.ServiceAgreementMode,
                agreements.Select(value => value.ServiceAgreementDefinitionId).ToArray()));
        version.Fingerprint = ArtifactDefinitionFingerprint.Compute(draft);
        mutation?.Invoke(definition, version, rule, technologies, agreements);
        f.Db.Set<ArtifactDefinition>().Add(definition); f.Db.Set<ArtifactDefinitionVersion>().Add(version);
        if (!omitRule) f.Db.Set<ArtifactDefinitionApplicabilityRule>().Add(rule);
        f.Db.Set<ArtifactDefinitionTechnologyApplicability>().AddRange(technologies);
        f.Db.Set<ArtifactDefinitionServiceAgreementApplicability>().AddRange(agreements);
        Assert.Equal(EntityState.Added, f.Db.Entry(version).State);
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        return version;
    }
}
