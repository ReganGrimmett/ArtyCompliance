using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed record AssessmentCollectionChoice(Guid ArtifactId, string Name, string CollectionMethod, bool Available, string? UnavailableReason);
public sealed record AssessmentCollectionChoices(Guid TargetOrganizationId, Guid AssessmentId, IReadOnlyList<AssessmentCollectionChoice> Items);

// Resolution is server-only; the normal collection request contains Artifact selections, not runtime configuration.
public sealed class AssessmentArtimationCollectionResolver(TenantDbContext db)
{
    public async Task<AssessmentCollectionChoices> ReadAsync(Guid target, Guid assessment, ActiveSecurityContext current, CancellationToken ct = default)
    {
        ArtimationRunAdmissionAuthority.Require(current, target, assessment);
        var mappings = await new OrganizationArtifactTenantService(db).ResolveAssessmentArtifactMappingsAsync(target, assessment, ct: ct);
        var ids = mappings.Keys.ToArray();
        var rows = await db.Artifacts.AsNoTracking().Where(x => ids.Contains(x.Id)).OrderBy(x => x.Name).ThenBy(x => x.Id).ToArrayAsync(ct);
        var items = new List<AssessmentCollectionChoice>();
        foreach (var row in rows)
        {
            string? reason = null;
            try { await ResolveAsync(target, assessment, row.Id, "preview", current, ct); }
            catch (ArtimationRunAdmissionException error) { reason = error.Message; }
            items.Add(new(row.Id, row.Name, row.CollectionMethod, reason is null, reason));
        }
        return new(target, assessment, items);
    }

    internal async Task<AdmitManualArtimationRunCommand> ResolveAsync(Guid target, Guid? assessment, Guid artifactId, string key,
        ActiveSecurityContext current, CancellationToken ct)
    {
        ArtimationRunAdmissionAuthority.Require(current, target, assessment);
        IReadOnlyDictionary<Guid, Guid[]>? mapping = null;
        if (assessment.HasValue)
        {
            var owner = await db.Assessments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assessment, ct);
            if (owner is null) throw Denied("The Assessment is unavailable.");
            if (owner.IsFinalized || owner.WorkflowState == "Archived") throw Denied("This Assessment is read only.");
            mapping = await new OrganizationArtifactTenantService(db).ResolveAssessmentArtifactMappingsAsync(target, assessment.Value, artifactId, ct);
            if (!mapping.ContainsKey(artifactId)) throw Denied("Artifact scope or framework mappings do not match this Assessment.");
        }
        var artifact = await db.Artifacts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == artifactId && x.OwnerOrganizationId == target &&
            x.OwnershipKind == "Organization" && !x.IsArchived && !x.IsDeleted, ct);
        if (artifact is null || artifact.CollectionMethod != "Automatic" || artifact.PublicationState == "PendingApproval") throw Denied("This Artifact does not have automatic collection configured.");
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.ArtifactId == artifactId && x.TargetOrganizationId == target, ct);
        if (config is null || !config.ArtimationVersionId.HasValue || !artifact.ArtifactDefinitionId.HasValue || !artifact.ArtifactDefinitionVersionId.HasValue)
            throw Denied("Publish this Artifact's automation before collecting.");
        var publication = await db.ArtifactDefinitionVersions.AsNoTracking().Include(x => x.Definition).SingleOrDefaultAsync(x =>
            x.Id == artifact.ArtifactDefinitionVersionId && x.ArtifactDefinitionId == artifact.ArtifactDefinitionId &&
            x.ArtimationDefinitionId == config.ArtimationDefinitionId && x.ArtimationVersionId == config.ArtimationVersionId &&
            x.Definition.Status != "Retired", ct);
        if (publication is null) throw Denied("The exact published automation binding is unavailable.");
        if (assessment.HasValue)
        {
            var publishedObjectives = await new ArtifactApplicabilityTenantService(db).GetApplicableAssessmentControlsAsync(assessment.Value, publication.Id, ct);
            if (mapping![artifactId].Any(node => !publishedObjectives.Any(x => x.AssessmentFrameworkNodeId == node)))
                throw Denied("Publish this Artifact automation again to include its current Objective mappings.");
        }
        var origin = await db.Set<ArtifactArtimationOrigin>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.ArtifactDefinitionId == publication.ArtifactDefinitionId && x.ArtifactId == artifactId && x.TargetOrganizationId == target, ct);
        if (origin is null) throw Denied("The immutable originating Artifact binding is unavailable.");
        try { if(await ArtifactArtimationOriginAuthority.RequireAsync(db,target,publication.ArtifactDefinitionId,assessment,ct)!=artifactId)
            throw Denied("The immutable originating Artifact binding is unavailable."); }
        catch(ArtimationPolicyException) { throw Denied("The Artifact's saved Assessment scope or originating automation binding is unavailable. Review its settings before collecting."); }
        var recipe = await db.ArtimationVersions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == publication.ArtimationVersionId &&
            x.ArtimationDefinitionId == publication.ArtimationDefinitionId, ct) ?? throw Denied("The published Recipe is unavailable.");
        (Guid ConnectionId, Guid VersionId) selected;
        try { selected = await ArtifactExecutionConnectionResolver.ResolveAsync(db, target, config.IntegrationConnectionId,
            recipe.ServiceType, ArtimationGovernanceRules.DeserializeStringArray(recipe.SupportedCloudEnvironmentsJson),
            ArtimationGovernanceRules.DeserializeStringArray(recipe.DestinationHostsJson), ct, exactHosts: false); }
        catch (ArtimationPolicyException e) { throw Denied(e.Message); }
        // Source provenance, hosts, cloud, secret references, runner and storage authority are rechecked by canonical admission/runtime.
        return new(publication.ArtifactDefinitionId, publication.Id, selected.ConnectionId, selected.VersionId, assessment, key)
        { SelectionArtifactId = artifactId, SelectionConfigurationToken = config.ConcurrencyToken };
    }
    public async Task<AssessmentCollectionChoice> ReadArtifactAsync(Guid target, Guid artifactId, ActiveSecurityContext current, CancellationToken ct = default)
    {
        var artifact = await db.Artifacts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == artifactId && x.OwnerOrganizationId == target &&
            x.OwnershipKind == "Organization" && !x.IsDeleted, ct) ?? throw new ArtimationNotFoundException("Artifact not found.");
        string? reason = null;
        ArtimationRunAdmissionAuthority.Require(current,target,null);
        try { await ResolveAsync(target, null, artifactId, "preview", current, ct); }
        catch (ArtimationRunAdmissionException error) { reason = error.Message; }
        return new(artifact.Id, artifact.Name, artifact.CollectionMethod, reason is null, reason);
    }
    internal static ArtimationRunAdmissionException Denied(string message) => new(409, "artimation.collection.configuration_required", message);
}

public sealed partial class ArtimationRunAdmissionService
{
    // Called only by the selection endpoint. No HTTP body can set the internal selection provenance fields.
    public Task<ArtimationRunAdmissionResult> AdmitAssessmentArtifactAsync(TenantDbContext db, Guid target, Guid assessment, Guid artifact,
        string key, ActiveSecurityContext current, CancellationToken ct = default) => AdmitConfiguredArtifactAsync(db, target, assessment, artifact, key, current, ct);

    public async Task<ArtimationRunAdmissionResult> AdmitConfiguredArtifactAsync(TenantDbContext db, Guid target, Guid? assessment, Guid artifact,
        string key, ActiveSecurityContext current, CancellationToken ct = default)
    {
        ArtimationRunAdmissionAuthority.Require(current, target, assessment);
        var existing = await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(x => x.TargetOrganizationId == target && x.IdempotencyKey == key, ct);
        if (existing is not null)
        {
            var origin = await db.Set<ArtifactArtimationOrigin>().AsNoTracking().SingleOrDefaultAsync(x =>
                x.ArtifactDefinitionId == existing.ArtifactDefinitionId && x.TargetOrganizationId == target, ct);
            if (existing.OperationKind != "Manual" || existing.AssessmentId != assessment || origin?.ArtifactId != artifact) throw IdempotencyConflict();
            var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(x => x.Id == existing.JobId && x.TargetOrganizationId == target, ct);
            // Recover the committed original pins, never resolve changed defaults into a second execution.
            // Canonical replay still checks the complete Actor seal, source authority and exact immutable job/binding.
            return await AdmitManualAsync(db, target, new(existing.ArtifactDefinitionId, existing.ArtifactDefinitionVersionId,
                existing.ConnectionId, existing.ConnectionVersionId, assessment, key, job.MaxAttempts, job.RetryBaseDelaySeconds, job.TimeoutSeconds), current, ct);
        }
        var command = await new AssessmentArtimationCollectionResolver(db).ResolveAsync(target, assessment, artifact, key, current, ct);
        return await AdmitManualAsync(db, target, command, current, ct);
    }

    private static async Task EnsureSelectionRequirementAsync(TenantDbContext db, Guid target, AdmitManualArtimationRunCommand command,
        ArtifactDefinitionVersion publication, PublishedArtimationRecipeDescriptor recipe, ArtimationActorContext actor, CancellationToken ct)
    {
        if (!command.SelectionArtifactId.HasValue) return;
        var assessmentId = command.AssessmentId; var artifactId = command.SelectionArtifactId.Value;
        if (db.Database.IsRelational())
        {
            // Serialize scope edits and first materialization for this Assessment, while holding the canonical publication/Connection fences.
            if (assessmentId.HasValue) await db.Database.ExecuteSqlRawAsync("SELECT 1 FROM assessments WHERE \"Id\" = {0} FOR UPDATE", [assessmentId.Value], ct);
            await db.Database.ExecuteSqlRawAsync("SELECT 1 FROM organization_artifact_configurations WHERE \"ArtifactId\" = {0} FOR SHARE", [artifactId], ct);
        }
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.ArtifactId == artifactId && x.TargetOrganizationId == target, ct);
        if (config is null || config.ConcurrencyToken != command.SelectionConfigurationToken || (config.IntegrationConnectionId.HasValue && config.IntegrationConnectionId != command.ConnectionId) ||
            config.ArtimationDefinitionId != recipe.ArtimationDefinitionId || config.ArtimationVersionId != recipe.ArtimationVersionId)
            throw AssessmentArtimationCollectionResolver.Denied("Artifact configuration changed. Reload collection choices.");
        var resolved = await ArtifactExecutionConnectionResolver.ResolveAsync(db, target, config.IntegrationConnectionId, recipe.ServiceType,
            recipe.SupportedCloudEnvironments, recipe.DestinationHosts, ct, exactHosts: false);
        if (resolved.ConnectionId != command.ConnectionId || resolved.VersionId != command.ConnectionVersionId)
            throw AssessmentArtimationCollectionResolver.Denied("Approved collection configuration changed. Retry collection.");
        var origin = await ArtifactArtimationOriginAuthority.RequireAsync(db, target, publication.ArtifactDefinitionId, assessmentId, ct, true);
        if (origin != artifactId) throw AssessmentMismatch();
        var artifact = await db.Artifacts.AsNoTracking().SingleAsync(x => x.Id == artifactId, ct);
        if (artifact.ArtifactDefinitionId != publication.ArtifactDefinitionId || artifact.ArtifactDefinitionVersionId != publication.Id) throw AssessmentMismatch();
        if (!assessmentId.HasValue) return; // Artifact collection does not mutate Assessment relationships.
        var assessment = await db.Assessments.SingleOrDefaultAsync(x => x.Id == assessmentId, ct);
        if (assessment is null || assessment.IsFinalized || assessment.WorkflowState == "Archived") throw AssessmentMismatch();
        var mappings = await new OrganizationArtifactTenantService(db).ResolveAssessmentArtifactMappingsAsync(target, assessmentId.Value, artifactId, ct);
        if (!mappings.TryGetValue(artifactId, out var nodeIds) || nodeIds.Length == 0) throw AssessmentMismatch();
        var publishedObjectives = await new ArtifactApplicabilityTenantService(db).GetApplicableAssessmentControlsAsync(assessmentId.Value, publication.Id, ct);
        if (nodeIds.Any(node => !publishedObjectives.Any(x => x.AssessmentFrameworkNodeId == node))) throw AssessmentMismatch();
        var existing = await db.AssessmentArtifactRequirements.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentId == assessmentId && x.ArtifactDefinitionId == publication.ArtifactDefinitionId, ct);
        if (existing is not null)
        {
            if (existing.ArtifactDefinitionVersionId != publication.Id || existing.ArtimationDefinitionId != recipe.ArtimationDefinitionId ||
                existing.ArtimationVersionId != recipe.ArtimationVersionId || existing.ArtifactId.HasValue && existing.ArtifactId != artifactId) throw AssessmentMismatch();
            return; // Historical pins are never repointed.
        }
        var nodes = await db.AssessmentFrameworkNodes.AsNoTracking().Where(x => nodeIds.Contains(x.Id) && x.AssessmentId == assessmentId).ToArrayAsync(ct);
        var requirement = new AssessmentArtifactRequirement { AssessmentId = assessmentId.Value, ArtifactDefinitionId = publication.ArtifactDefinitionId,
            ArtifactDefinitionVersionId = publication.Id, ArtifactId = artifactId, DefinitionKey = publication.Definition.Key,
            Name = publication.Name, ArtifactType = publication.ArtifactType, RequirementLevel = publication.RequirementLevel,
            CollectionMethod = publication.CollectionMethod, CollectionInstructions = publication.CollectionInstructions,
            ExpectedEvidenceMetadataJson = publication.ExpectedEvidenceMetadataJson, CustomFieldSchemaRegistryId = publication.CustomFieldSchemaRegistryId,
            CustomFieldSchemaVersionNumber = publication.CustomFieldSchemaVersionNumber, ArtimationDefinitionId = recipe.ArtimationDefinitionId,
            ArtimationVersionId = recipe.ArtimationVersionId };
        db.AssessmentArtifactRequirements.Add(requirement);
        foreach (var node in nodes) db.Set<AssessmentArtifactRequirementControlBinding>().Add(new() { AssessmentId = assessmentId.Value,
            AssessmentArtifactRequirementId = requirement.Id, AssessmentFrameworkNodeId = node.Id, ArtifactDefinitionVersionId = publication.Id,
            FrameworkVersionIdSnapshot = node.FrameworkVersionId, LogicalNodeIdSnapshot = node.LogicalNodeId, NodeKeySnapshot = node.NodeKey,
            CodeSnapshot = node.Code, TitleSnapshot = node.Title });
        assessment.VersionNumber++; assessment.ConcurrencyToken = Guid.NewGuid(); assessment.UpdatedAtUtc = DateTime.UtcNow;
        db.AssessmentRevisions.Add(new() { AssessmentId = assessmentId.Value, VersionNumber = assessment.VersionNumber,
            EventType = "ArtifactCollectionRequirementMaterialized", ChangedByUserId = actor.UserId!.Value,
            ActorOrganizationId = actor.ActorOrganizationId, TargetOrganizationId = target, AccessPath = actor.AccessPath,
            Designation = actor.Designation, AccessGrantId = actor.AccessGrantId, SnapshotJson = JsonSerializer.Serialize(new {
                artifactId, requirement.Id, requirement.ArtifactDefinitionId, requirement.ArtifactDefinitionVersionId,
                requirement.ArtimationDefinitionId, requirement.ArtimationVersionId, objectiveIds = nodeIds }) });
        // Canonical binding reads persisted requirements. This remains inside the admission's owned transaction;
        // every subsequent binding/runtime failure rolls the entire requirement and job operation back.
        await db.SaveChangesAsync(ct);
    }
}