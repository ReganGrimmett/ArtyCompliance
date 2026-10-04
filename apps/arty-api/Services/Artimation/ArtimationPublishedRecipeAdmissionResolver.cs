using System.Data;
using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

/// <summary>Identifier-only published authority; all scopes and lifecycle locks remain held through the target commit.</summary>
public sealed class ArtimationPublishedRecipeAdmissionResolver(
    IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants) : IArtimationPublishedRecipeAdmissionResolver
{
    public async Task<ArtimationPublishedRecipeAdmissionLease> AcquireAsync(TenantDbContext targetDb,
        Guid targetOrganizationId, Guid artifactDefinitionId, Guid artifactDefinitionVersionId,
        ArtimationConnectionAuthorityLease connectionAuthority,
        CancellationToken cancellationToken = default)
    {
        var resources = new List<IAsyncDisposable>();
        var organizationFences = new HashSet<Guid>();
        try
        {
            ArgumentNullException.ThrowIfNull(connectionAuthority);
            if (connectionAuthority.IsDisposed || connectionAuthority.IsCommitted || connectionAuthority.State.Descriptor.TargetOrganizationId != targetOrganizationId ||
                (connectionAuthority.HoldsTargetOrganizationFence &&
                 (connectionAuthority.State.SourceAdmission!.TargetOrganizationId != targetOrganizationId ||
                  (targetDb.Database.IsRelational() && !connectionAuthority.OwnsTenantTransaction))))
                throw ArtimationRunAdmissionFences.Unavailable();
            ArtimationRunAdmissionFences.RequireProvider(targetDb);
            var control = await controlPlanes.OpenAsync(cancellationToken);
            resources.Add(control);
            ArtimationRunAdmissionFences.RequireProvider(control.Db);
            if (control.Db.Database.IsRelational()) resources.Add(await control.Db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, cancellationToken));
            // Do not independently reacquire a SHARE lock already held by the exact live source lease.
            // A queued Organization UPDATE could wait for that lease while blocking this second session.
            if (!connectionAuthority.HoldsTargetOrganizationFence)
            {
                await RequireOrganizationAsync(control.Db, targetOrganizationId, cancellationToken);
                organizationFences.Add(targetOrganizationId);
            }
            await ArtimationRunAdmissionFences.LockAsync<ArtifactDefinition>(targetDb, artifactDefinitionId, cancellationToken);
            var artifact = await targetDb.Set<ArtifactDefinitionVersion>().AsNoTracking()
                .Include(value => value.Definition).Include(value => value.FrameworkMappings)
                .Include(value => value.Relationships).SingleOrDefaultAsync(value =>
                    value.Id == artifactDefinitionVersionId && value.ArtifactDefinitionId == artifactDefinitionId,
                    cancellationToken) ?? throw new ArtimationNotFoundException("Published Artifact version was not found in the Target Organization.");
            if (artifact.Definition.Status is not ("Draft" or "Published") || artifact.VersionNumber < 1 ||
                !artifact.Definition.CurrentPublishedVersionNumber.HasValue ||
                artifact.Definition.CurrentPublishedVersionNumber < artifact.VersionNumber ||
                artifact.CollectionMethod is not (ArtifactCollectionMethods.Automatic or ArtifactCollectionMethods.Artimation) ||
                !artifact.ArtimationDefinitionId.HasValue || artifact.ArtimationDefinitionId == Guid.Empty ||
                !artifact.ArtimationVersionId.HasValue || artifact.ArtimationVersionId == Guid.Empty ||
                !ArtifactDefinitionValidator.ValidateSource(artifact.Definition.SourceType, artifact.Definition.SourceOrganizationId).IsValid)
                throw InvalidArtifact();
            await VerifyArtifactAsync(targetDb, artifact, cancellationToken);

            var expectedSource = artifact.Definition.SourceType switch
            {
                ArtifactDefinitionSourceTypes.Customer => ArtimationRecipeSourceTypes.Organization,
                ArtifactDefinitionSourceTypes.Provider => ArtimationRecipeSourceTypes.Provider,
                ArtifactDefinitionSourceTypes.Arty or ArtifactDefinitionSourceTypes.Framework => ArtimationRecipeSourceTypes.Arty,
                _ => throw InvalidArtifact()
            };
            Guid? owner = expectedSource == ArtimationRecipeSourceTypes.Arty ? null : artifact.Definition.SourceOrganizationId;
            if (expectedSource == ArtimationRecipeSourceTypes.Organization && owner != targetOrganizationId) throw InvalidArtifact();
            TenantDbContext recipeDb = targetDb;
            if (owner.HasValue && owner != targetOrganizationId)
            {
                await RequireOrganizationAsync(control.Db, owner.Value, cancellationToken);
                organizationFences.Add(owner.Value);
                var scope = await runtimeTenants.OpenAsync(owner.Value, cancellationToken);
                resources.Add(scope);
                recipeDb = scope.Db;
                ArtimationRunAdmissionFences.RequireProvider(recipeDb);
                if (recipeDb.Database.IsRelational()) resources.Add(await recipeDb.Database.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted, cancellationToken));
            }
            await ArtimationRunAdmissionFences.LockAsync<ArtimationDefinition>(recipeDb, artifact.ArtimationDefinitionId.Value, cancellationToken);
            var version = await recipeDb.ArtimationVersions.AsNoTracking().Include(value => value.Definition)
                .SingleOrDefaultAsync(value => value.Id == artifact.ArtimationVersionId.Value &&
                    value.ArtimationDefinitionId == artifact.ArtimationDefinitionId.Value, cancellationToken)
                ?? throw new ArtimationNotFoundException("The exact published Recipe version was not found in its canonical owner scope.");
            if (version.Definition.Status is not (ArtimationLifecycleStatuses.Draft or ArtimationLifecycleStatuses.Published) ||
                version.Definition.SourceType != expectedSource || version.Definition.OwnerOrganizationId != owner ||
                version.VersionNumber < 1 || !version.Definition.CurrentPublishedVersionNumber.HasValue ||
                version.Definition.CurrentPublishedVersionNumber < version.VersionNumber)
                throw InvalidRecipe();
            var normalized = ArtimationGovernanceRules.NormalizeRecipeDraft(new ArtimationRecipeDraft(
                version.Name, version.Description, version.SchemaVersion, version.RunnerType, version.ServiceType,
                version.RecipeJson, ReadArray(version.SupportedCloudEnvironmentsJson), ReadArray(version.DestinationHostsJson)));
            if (ArtimationFingerprint.ComputeRecipe(normalized) != version.Fingerprint) throw InvalidRecipe();
            var descriptor = await new ArtimationRecipeTenantService(recipeDb).GetPublishedDescriptorAsync(
                version.ArtimationDefinitionId, version.Id, cancellationToken);
            var compiled = ArtimationWorkflowCompiler.CompileForPublication(normalized.SchemaVersion,
                normalized.RecipeJson, normalized.RunnerType, normalized.ServiceType);
            var planJson = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(compiled.Plan, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            if (descriptor.ExecutablePlanSchemaVersion != compiled.Plan.PlanSchemaVersion ||
                descriptor.ExecutablePlanFingerprint != compiled.Plan.Fingerprint ||
                descriptor.WorkflowCompatibilityMode != compiled.Plan.CompatibilityMode ||
                descriptor.ExecutablePlanJson is null || ArtimationFingerprint.CanonicalizeJson(descriptor.ExecutablePlanJson) != planJson)
                throw InvalidRecipe();
            var lease = new ArtimationPublishedRecipeAdmissionLease(new(artifact, descriptor), resources.ToArray());
            lease.SetOrganizationProof(connectionAuthority, organizationFences);
            resources.Clear();
            return lease;
        }
        catch (DbException) { throw ArtimationRunAdmissionFences.Unavailable(); }
        catch (JsonException) { throw InvalidRecipe(); }
        catch (ArtimationValidationException) { throw InvalidRecipe(); }
        catch (ArgumentException) { throw InvalidRecipe(); }
        finally
        {
            Exception? failure = null;
            foreach (var resource in resources.AsEnumerable().Reverse())
            {
                try { await resource.DisposeAsync(); }
                catch (Exception exception) { failure ??= exception; }
            }
            if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static async Task RequireOrganizationAsync(ArtyDbContext db, Guid organizationId, CancellationToken cancellationToken)
    {
        await ArtimationRunAdmissionFences.LockAsync<Organization>(db, organizationId, cancellationToken);
        if (!await db.Organizations.AsNoTracking().AnyAsync(value => value.Id == organizationId && value.IsActive, cancellationToken))
            throw new ArtimationRunAdmissionException(409, "artimation.run.organization.inactive", "The Target or Recipe owner Organization is unavailable for admission.");
    }

    private static IReadOnlyList<string> ReadArray(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array ||
            document.RootElement.EnumerateArray().Any(value => value.ValueKind != JsonValueKind.String)) throw InvalidRecipe();
        return document.RootElement.EnumerateArray().Select(value => value.GetString()!).ToArray();
    }

    private static async Task VerifyArtifactAsync(TenantDbContext db, ArtifactDefinitionVersion version, CancellationToken cancellationToken)
    {
        var rule = await db.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking()
            .SingleOrDefaultAsync(value => value.ArtifactDefinitionVersionId == version.Id, cancellationToken) ?? throw InvalidArtifact();
        var technologies = await db.Set<ArtifactDefinitionTechnologyApplicability>().AsNoTracking()
            .Where(value => value.ArtifactDefinitionVersionId == version.Id).Select(value => value.InScopeTechnologyDefinitionId).ToArrayAsync(cancellationToken);
        var agreements = await db.Set<ArtifactDefinitionServiceAgreementApplicability>().AsNoTracking()
            .Where(value => value.ArtifactDefinitionVersionId == version.Id).Select(value => value.ServiceAgreementDefinitionId).ToArrayAsync(cancellationToken);
        var draft = new ArtifactDefinitionDraft(version.Name, version.Description, version.ArtifactType,
            version.RequirementLevel, version.CollectionMethod, version.CollectionInstructions, version.ExpectedEvidenceMetadataJson,
            version.CustomFieldSchemaRegistryId, version.CustomFieldSchemaVersionNumber, version.ArtimationDefinitionId,
            version.ArtimationVersionId, version.EffectiveFromUtc, version.EffectiveToUtc,
            version.FrameworkMappings.Select(value => new ArtifactDefinitionFrameworkMappingInput(
                value.FrameworkId, value.FrameworkVersionId, value.LogicalNodeId, value.MappingScope)).ToArray(),
            version.Relationships.Select(value => new ArtifactDefinitionRelationshipInput(value.RelationshipType,
                value.TargetId, value.ReferenceMode, value.TargetVersionId, value.LogicalNodeId)).ToArray(),
            new ArtifactApplicabilityDraft(rule.TechnologyMode, technologies, rule.ServiceAgreementMode, agreements));
        try { if (ArtifactDefinitionFingerprint.Compute(draft) != version.Fingerprint) throw InvalidArtifact(); }
        catch (ArgumentException) { throw InvalidArtifact(); }
    }

    private static ArtimationRunAdmissionException InvalidArtifact() => new(409,
        "artimation.run.artifact.invalid", "The selected Artifact publication is invalid or unavailable for Artimation admission.");
    private static ArtimationRunAdmissionException InvalidRecipe() => new(409,
        "artimation.run.recipe.invalid", "The immutable Recipe publication does not match its stored authority and executable plan.");
}

internal static class ArtimationRunAdmissionFences
{
    internal static void RequireProvider(DbContext db)
    {
        if (!db.Database.IsRelational())
        {
            if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory") return;
            throw Unavailable();
        }
        if (db.Database.ProviderName != "Npgsql.EntityFrameworkCore.PostgreSQL") throw Unavailable();
    }

    internal static async Task LockAsync<TEntity>(DbContext db, Guid id, CancellationToken cancellationToken) where TEntity : class
    {
        if (!db.Database.IsRelational()) return;
        if (db.Database.CurrentTransaction is null) throw Unavailable();
        var entity = db.Model.FindEntityType(typeof(TEntity)) ?? throw Unavailable();
        static string Quote(string value) => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        var table = Quote(entity.GetTableName() ?? throw Unavailable());
        if (entity.GetSchema() is { } schema) table = Quote(schema) + "." + table;
        // Table/schema identifiers come only from trusted EF model metadata and are quoted above; the selected ID remains a bound SQL parameter.
        var lockSql = $"SELECT 1 FROM {table} WHERE \"Id\" = {{0}} FOR SHARE";
        await db.Database.ExecuteSqlRawAsync(lockSql, new object[] { id }, cancellationToken);
    }

    internal static ArtimationRunAdmissionException Unavailable() => new(503,
        "artimation.run.authority_unavailable", "Published Artimation admission authority is temporarily unavailable.");
}