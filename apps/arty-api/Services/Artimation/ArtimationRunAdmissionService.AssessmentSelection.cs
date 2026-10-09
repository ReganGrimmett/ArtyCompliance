using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed record AssessmentCollectionEvidence(Guid ArtifactVersionId, int VersionNumber, string StorageState, string FileName, string ContentType, DateTime CollectedAtUtc,
    bool DownloadAvailable = false, string? DownloadUnavailableReason = null);
public sealed record AssessmentCollectionChoice(Guid ArtifactId, string Name, string CollectionMethod, bool Available, string? UnavailableReason,
    AssessmentCollectionEvidence? LatestEvidence = null);
public sealed record AssessmentCollectionChoices(Guid TargetOrganizationId, Guid AssessmentId, IReadOnlyList<AssessmentCollectionChoice> Items);
public sealed record AssessmentEvidenceStatusChoice(Guid ArtifactId, AssessmentCollectionEvidence? LatestEvidence);
public sealed record AssessmentEvidenceStatuses(Guid TargetOrganizationId, Guid AssessmentId, IReadOnlyList<AssessmentEvidenceStatusChoice> Items);
public sealed record ArtifactCollectionAssessmentChoice(Guid AssessmentId, string Name, string Status, bool Available, string? UnavailableReason);
public sealed record ArtifactCollectionReadiness(AssessmentCollectionChoice Item, IReadOnlyList<ArtifactCollectionAssessmentChoice> Assessments);

// Resolution is server-only; the normal collection request contains Artifact selections, not runtime configuration.
public sealed class AssessmentArtimationCollectionResolver(TenantDbContext db)
{
    public async Task<AssessmentCollectionChoices> ReadAsync(Guid target, Guid assessment, ActiveSecurityContext current, CancellationToken ct = default)
    {
        ArtimationRunAdmissionAuthority.Require(current, target, assessment);
        var mappings = await ResolveAssessmentMappingsAsync(target, assessment, null, ct);
        var ids = mappings.Keys.ToArray();
        var rows = await db.Artifacts.AsNoTracking().Where(x => ids.Contains(x.Id)).OrderBy(x => x.Name).ThenBy(x => x.Id).ToArrayAsync(ct);
        var items = new List<AssessmentCollectionChoice>();
        foreach (var row in rows)
        {
            string? reason = null;
            try { await ResolveAsync(target, assessment, row.Id, "preview", current, ct); }
            catch (ArtimationRunAdmissionException error) { reason = error.Message; }
            items.Add(new(row.Id, row.Name, row.CollectionMethod, reason is null, reason, await ReadLatestEvidenceAsync(target, assessment, row.Id, ct)));
        }
        return new(target, assessment, items);
    }

    public async Task<AssessmentEvidenceStatuses> ReadEvidenceStatusesAsync(Guid target, Guid assessment,
        ActiveSecurityContext current, CancellationToken ct = default)
    {
        if (current.TargetOrganizationId != target || current.AssessmentId.HasValue && current.AssessmentId != assessment ||
            !current.HasPermission(ArtyPermissions.Assessment.View) || !current.HasPermission(ArtyPermissions.Artifact.View))
            throw new UnauthorizedAccessException();
        var mappings = await ResolveAssessmentMappingsAsync(target, assessment, null, ct);
        var ids = mappings.Keys.ToArray();
        var items = new List<AssessmentEvidenceStatusChoice>();
        foreach (var artifactId in ids.OrderBy(x => x)) items.Add(new(artifactId, await ReadLatestEvidenceAsync(target, assessment, artifactId, ct)));
        return new(target, assessment, items);
    }
    public async Task<ArtifactCollectionReadiness> ReadArtifactCollectionAsync(Guid target, Guid artifactId,
        ActiveSecurityContext current, CancellationToken ct = default)
    {
        var item = await ReadArtifactAsync(target, artifactId, current, ct);
        var assessments = await ReadMatchingAssessmentsAsync(target, artifactId, current, ct);
        return new(item, assessments);
    }

    public async Task<Guid?> ResolveArtifactAssessmentAsync(Guid target, Guid artifactId, Guid? requestedAssessmentId,
        ActiveSecurityContext current, CancellationToken ct = default)
    {
        if (!current.HasPermission(ArtyPermissions.Assessment.View))
        {
            if (requestedAssessmentId.HasValue) throw new UnauthorizedAccessException();
            return null;
        }
        var choices = await ReadMatchingAssessmentsAsync(target, artifactId, current, ct);
        if (choices.Count == 0)
        {
            if (requestedAssessmentId.HasValue) throw Denied("The selected Assessment no longer matches this Artifact.");
            return null;
        }
        ArtifactCollectionAssessmentChoice? selected;
        if (requestedAssessmentId.HasValue)
            selected = choices.SingleOrDefault(x => x.AssessmentId == requestedAssessmentId.Value);
        else if (choices.Count == 1)
            selected = choices[0];
        else
            throw Denied("Select the Assessment that should receive this collected evidence.");
        if (selected is null) throw Denied("The selected Assessment no longer matches this Artifact.");
        if (!selected.Available) throw Denied(selected.UnavailableReason ?? "This Artifact is not ready to collect for the selected Assessment.");
        return selected.AssessmentId;
    }

    private async Task<IReadOnlyList<ArtifactCollectionAssessmentChoice>> ReadMatchingAssessmentsAsync(Guid target, Guid artifactId,
        ActiveSecurityContext current, CancellationToken ct)
    {
        ArtimationRunAdmissionAuthority.Require(current, target, null);
        if (!current.HasPermission(ArtyPermissions.Assessment.View)) return [];
        var candidates = await db.Assessments.AsNoTracking().Where(x => !x.IsFinalized && x.WorkflowState != "Archived")
            .OrderBy(x => x.Name).ThenBy(x => x.Id).Select(x => new { x.Id, x.Name, x.Status }).ToArrayAsync(ct);
        var choices = new List<ArtifactCollectionAssessmentChoice>();
        foreach (var candidate in candidates)
        {
            var mappings = await ResolveAssessmentMappingsAsync(target, candidate.Id, artifactId, ct);
            if (!mappings.ContainsKey(artifactId)) continue;
            string? reason = null;
            try { await ResolveAsync(target, candidate.Id, artifactId, "preview", current, ct); }
            catch (ArtimationRunAdmissionException error) { reason = error.Message; }
            choices.Add(new(candidate.Id, candidate.Name, candidate.Status, reason is null, reason));
        }
        return choices;
    }

    private async Task<IReadOnlyDictionary<Guid, Guid[]>> ResolveAssessmentMappingsAsync(Guid target, Guid assessment,
        Guid? artifactId, CancellationToken ct)
    {
        var current = await new OrganizationArtifactTenantService(db)
            .ResolveAssessmentArtifactMappingsAsync(target, assessment, artifactId, ct);
        var resolved = current.ToDictionary(x => x.Key, x => x.Value);
        var requirements = await db.AssessmentArtifactRequirements.AsNoTracking().Where(x =>
            x.AssessmentId == assessment && x.ArtifactId.HasValue && (!artifactId.HasValue || x.ArtifactId == artifactId))
            .Select(x => new { x.Id, ArtifactId = x.ArtifactId!.Value, x.ArtifactDefinitionVersionId }).ToArrayAsync(ct);
        foreach (var requirement in requirements)
        {
            var pinned = await db.Set<AssessmentArtifactRequirementControlBinding>().AsNoTracking().Where(x =>
                x.AssessmentId == assessment && x.AssessmentArtifactRequirementId == requirement.Id &&
                x.ArtifactDefinitionVersionId == requirement.ArtifactDefinitionVersionId)
                .Select(x => x.AssessmentFrameworkNodeId).Distinct().OrderBy(x => x).ToArrayAsync(ct);
            if (pinned.Length > 0) resolved[requirement.ArtifactId] = pinned;
        }
        return resolved;
    }
    private async Task<AssessmentCollectionEvidence?> ReadLatestEvidenceAsync(Guid targetOrganizationId, Guid assessmentId,
        Guid artifactId, CancellationToken ct)
    {
        var collected = await (from materialization in db.ArtimationEvidenceMaterializations.AsNoTracking()
            join output in db.ArtimationEvidenceOutputs.AsNoTracking() on materialization.Id equals output.MaterializationId
            join version in db.ArtifactVersions.AsNoTracking() on output.ArtifactVersionId equals (Guid?)version.Id
            where materialization.AssessmentId == assessmentId && materialization.OriginArtifactId == artifactId &&
                output.ArtifactId == artifactId && output.IsPrimary
            orderby version.VersionNumber descending, version.Id
            select new AssessmentCollectionEvidence(version.Id, version.VersionNumber, version.StorageState, version.FileName, version.ContentType,
                version.EvidenceObservedAtUtc ?? version.CreatedAtUtc, false, null)).FirstOrDefaultAsync(ct);
        if (collected is null)
        {
            var pinnedId = await db.AssessmentArtifactAssociations.AsNoTracking().Where(x => x.AssessmentId == assessmentId &&
                x.ArtifactId == artifactId && x.IsActive && x.ArtifactVersionId.HasValue).Select(x => x.ArtifactVersionId).FirstOrDefaultAsync(ct);
            if (!pinnedId.HasValue)
                pinnedId = await db.Artifacts.AsNoTracking().Where(x => x.Id == artifactId && x.AssessmentId == assessmentId)
                    .Select(x => x.CurrentVersionId).FirstOrDefaultAsync(ct);
            if (!pinnedId.HasValue) return null;
            collected = await db.ArtifactVersions.AsNoTracking().Where(x => x.Id == pinnedId.Value && x.ArtifactId == artifactId)
                .Select(x => new AssessmentCollectionEvidence(x.Id, x.VersionNumber, x.StorageState, x.FileName, x.ContentType,
                    x.EvidenceObservedAtUtc ?? x.CreatedAtUtc, false, null)).SingleOrDefaultAsync(ct);
        }
        if (collected is null) return null;
        var decision = await new ArtifactEvidenceGovernanceTenantService(db).EvaluateDownloadAsync(targetOrganizationId,
            assessmentId, artifactId, collected.ArtifactVersionId, DateTime.UtcNow, ct);
        return collected with { DownloadAvailable = decision.Allowed,
            DownloadUnavailableReason = decision.Allowed ? null : decision.Reason };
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
            mapping = await ResolveAssessmentMappingsAsync(target, assessment.Value, artifactId, ct);
            if (!mapping.ContainsKey(artifactId)) throw Denied("Artifact scope or framework mappings do not match this Assessment.");
        }
        var artifact = await db.Artifacts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == artifactId && x.OwnerOrganizationId == target &&
            x.OwnershipKind == "Organization" && !x.IsArchived && !x.IsDeleted, ct);
        if (artifact is null || artifact.CollectionMethod != "Automatic" || artifact.PublicationState == "PendingApproval") throw Denied("This Artifact does not have automatic collection configured.");
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.ArtifactId == artifactId && x.TargetOrganizationId == target, ct);
        if (config is null || !config.ArtimationVersionId.HasValue || !artifact.ArtifactDefinitionId.HasValue || !artifact.ArtifactDefinitionVersionId.HasValue)
            throw Denied("Publish this Artifact's automation before collecting.");
        var requirement = assessment.HasValue ? await db.AssessmentArtifactRequirements.AsNoTracking().SingleOrDefaultAsync(x =>
            x.AssessmentId == assessment.Value && x.ArtifactDefinitionId == artifact.ArtifactDefinitionId, ct) : null;
        if (requirement?.ArtifactId is { } pinnedArtifactId && pinnedArtifactId != artifactId)
            throw Denied("The Assessment's approved Artifact selection is unavailable.");
        // A collection confirmation is an explicit request to use the Artifact's
        // currently activated automation. Existing evidence remains pinned to its
        // immutable execution binding; an open Assessment's current requirement is
        // advanced transactionally during admission when the Artifact was republished.
        var publicationId = artifact.ArtifactDefinitionVersionId.Value;
        var artimationDefinitionId = config.ArtimationDefinitionId;
        var artimationVersionId = config.ArtimationVersionId;
        var publication = await db.ArtifactDefinitionVersions.AsNoTracking().Include(x => x.Definition).SingleOrDefaultAsync(x =>
            x.Id == publicationId && x.ArtifactDefinitionId == artifact.ArtifactDefinitionId &&
            x.ArtimationDefinitionId == artimationDefinitionId && x.ArtimationVersionId == artimationVersionId &&
            x.Definition.Status != "Retired", ct);
        if (publication is null) throw Denied("The Assessment's exact approved automation version is unavailable.");
        if (assessment.HasValue)
        {
            if (requirement is null)
            {
                var publishedObjectives = await new ArtifactApplicabilityTenantService(db).GetApplicableAssessmentControlsAsync(assessment.Value, publication.Id, ct);
                if (mapping![artifactId].Any(node => !publishedObjectives.Any(x => x.AssessmentFrameworkNodeId == node)))
                    throw Denied("Publish this Artifact automation again to include its current Objective mappings.");
            }
            else if (requirement.ArtifactDefinitionVersionId == publication.Id &&
                requirement.ArtimationDefinitionId == artimationDefinitionId &&
                requirement.ArtimationVersionId == artimationVersionId)
            {
                var pinnedObjectives = await db.Set<AssessmentArtifactRequirementControlBinding>().AsNoTracking().Where(x =>
                    x.AssessmentId == assessment.Value && x.AssessmentArtifactRequirementId == requirement.Id &&
                    x.ArtifactDefinitionVersionId == publication.Id).Select(x => x.AssessmentFrameworkNodeId).ToArrayAsync(ct);
                if (pinnedObjectives.Length == 0 || pinnedObjectives.Any(node => !mapping![artifactId].Contains(node)))
                    throw Denied("The Assessment's approved Objective mapping is unavailable.");
            }
            else
            {
                var publishedObjectives = await new ArtifactApplicabilityTenantService(db)
                    .GetApplicableAssessmentControlsAsync(assessment.Value, publication.Id, ct);
                if (mapping![artifactId].Any(node => !publishedObjectives.Any(x => x.AssessmentFrameworkNodeId == node)))
                    throw Denied("Publish this Artifact automation again to include its current Objective mappings.");
            }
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

    internal Task<ArtimationRunAdmissionResult> AdmitAssessmentArtifactInSessionAsync(TenantDbContext db, Guid target, Guid assessment, Guid artifact,
        string key, Guid collectionSessionId, ActiveSecurityContext current, CancellationToken ct = default) =>
        AdmitConfiguredArtifactAsync(db, target, assessment, artifact, key, current, ct, collectionSessionId);

    public async Task<ArtimationRunAdmissionResult> AdmitConfiguredArtifactAsync(TenantDbContext db, Guid target, Guid? assessment, Guid artifact,
        string key, ActiveSecurityContext current, CancellationToken ct = default, Guid? collectionSessionId = null)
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
        if (collectionSessionId.HasValue) command = command with { SelectionCollectionSessionId = collectionSessionId };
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
        if (config is null || config.ConcurrencyToken != command.SelectionConfigurationToken ||
            config.IntegrationConnectionId.HasValue && config.IntegrationConnectionId != command.ConnectionId)
            throw AssessmentArtimationCollectionResolver.Denied("Artifact configuration changed. Reload collection choices.");
        var existing = assessmentId.HasValue ? await db.AssessmentArtifactRequirements.SingleOrDefaultAsync(x =>
            x.AssessmentId == assessmentId.Value && x.ArtifactDefinitionId == publication.ArtifactDefinitionId, ct) : null;
        if (config.ArtimationDefinitionId != recipe.ArtimationDefinitionId || config.ArtimationVersionId != recipe.ArtimationVersionId)
            throw AssessmentArtimationCollectionResolver.Denied("Artifact configuration changed. Reload collection choices.");
        var resolved = await ArtifactExecutionConnectionResolver.ResolveAsync(db, target, config.IntegrationConnectionId, recipe.ServiceType,
            recipe.SupportedCloudEnvironments, recipe.DestinationHosts, ct, exactHosts: false);
        if (resolved.ConnectionId != command.ConnectionId || resolved.VersionId != command.ConnectionVersionId)
            throw AssessmentArtimationCollectionResolver.Denied("Approved collection configuration changed. Retry collection.");
        var origin = await ArtifactArtimationOriginAuthority.RequireAsync(db, target, publication.ArtifactDefinitionId, assessmentId, ct, true);
        if (origin != artifactId) throw AssessmentMismatch();
        var artifact = await db.Artifacts.AsNoTracking().SingleAsync(x => x.Id == artifactId, ct);
        if (artifact.ArtifactDefinitionId != publication.ArtifactDefinitionId || artifact.ArtifactDefinitionVersionId != publication.Id)
            throw AssessmentMismatch();
        if (!assessmentId.HasValue) return; // Artifact collection does not mutate Assessment relationships.
        var assessment = await db.Assessments.SingleOrDefaultAsync(x => x.Id == assessmentId, ct);
        if (assessment is null || assessment.IsFinalized || assessment.WorkflowState == "Archived") throw AssessmentMismatch();
        if (existing is not null && existing.ArtifactDefinitionVersionId == publication.Id &&
            existing.ArtimationDefinitionId == recipe.ArtimationDefinitionId &&
            existing.ArtimationVersionId == recipe.ArtimationVersionId)
        {
            if (existing.ArtifactId.HasValue && existing.ArtifactId != artifactId) throw AssessmentMismatch();
            var pinnedObjectives = await db.Set<AssessmentArtifactRequirementControlBinding>().AsNoTracking().Where(x =>
                x.AssessmentId == assessmentId.Value && x.AssessmentArtifactRequirementId == existing.Id &&
                x.ArtifactDefinitionVersionId == publication.Id).Select(x => x.AssessmentFrameworkNodeId).Distinct().ToArrayAsync(ct);
            var validPinnedObjectives = await db.AssessmentFrameworkNodes.AsNoTracking().CountAsync(x =>
                x.AssessmentId == assessmentId.Value && pinnedObjectives.Contains(x.Id), ct);
            if (pinnedObjectives.Length == 0 || validPinnedObjectives != pinnedObjectives.Length) throw AssessmentMismatch();
            return;
        }
        var mappings = await new OrganizationArtifactTenantService(db).ResolveAssessmentArtifactMappingsAsync(target, assessmentId.Value, artifactId, ct);
        if (!mappings.TryGetValue(artifactId, out var nodeIds) || nodeIds.Length == 0) throw AssessmentMismatch();
        var publishedObjectives = await new ArtifactApplicabilityTenantService(db).GetApplicableAssessmentControlsAsync(assessmentId.Value, publication.Id, ct);
        if (nodeIds.Any(node => !publishedObjectives.Any(x => x.AssessmentFrameworkNodeId == node))) throw AssessmentMismatch();
        var nodes = await db.AssessmentFrameworkNodes.AsNoTracking().Where(x => nodeIds.Contains(x.Id) && x.AssessmentId == assessmentId).ToArrayAsync(ct);
        var requirement = existing ?? new AssessmentArtifactRequirement { AssessmentId = assessmentId.Value,
            ArtifactDefinitionId = publication.ArtifactDefinitionId };
        var previousPins = existing is null ? null : new
        {
            existing.ArtifactDefinitionVersionId,
            existing.ArtimationDefinitionId,
            existing.ArtimationVersionId,
            existing.ConcurrencyToken
        };
        requirement.ArtifactDefinitionVersionId = publication.Id;
        requirement.ArtifactId = artifactId;
        requirement.DefinitionKey = publication.Definition.Key;
        requirement.Name = publication.Name;
        requirement.ArtifactType = publication.ArtifactType;
        requirement.RequirementLevel = publication.RequirementLevel;
        requirement.CollectionMethod = publication.CollectionMethod;
        requirement.CollectionInstructions = publication.CollectionInstructions;
        requirement.ExpectedEvidenceMetadataJson = publication.ExpectedEvidenceMetadataJson;
        requirement.CustomFieldSchemaRegistryId = publication.CustomFieldSchemaRegistryId;
        requirement.CustomFieldSchemaVersionNumber = publication.CustomFieldSchemaVersionNumber;
        requirement.ArtimationDefinitionId = recipe.ArtimationDefinitionId;
        requirement.ArtimationVersionId = recipe.ArtimationVersionId;
        requirement.Status = AssessmentArtifactRequirementStatuses.Pending;
        requirement.SatisfiedAtUtc = null;
        requirement.UpdatedAtUtc = existing is null ? null : DateTime.UtcNow;
        requirement.ConcurrencyToken = Guid.NewGuid();
        if (existing is null)
        {
            requirement.MaterializedAtUtc = DateTime.UtcNow;
            db.AssessmentArtifactRequirements.Add(requirement);
        }
        foreach (var node in nodes) db.Set<AssessmentArtifactRequirementControlBinding>().Add(new() { AssessmentId = assessmentId.Value,
            AssessmentArtifactRequirementId = requirement.Id, AssessmentFrameworkNodeId = node.Id, ArtifactDefinitionVersionId = publication.Id,
            FrameworkVersionIdSnapshot = node.FrameworkVersionId, LogicalNodeIdSnapshot = node.LogicalNodeId, NodeKeySnapshot = node.NodeKey,
            CodeSnapshot = node.Code, TitleSnapshot = node.Title });
        assessment.VersionNumber++; assessment.ConcurrencyToken = Guid.NewGuid(); assessment.UpdatedAtUtc = DateTime.UtcNow;
        db.AssessmentRevisions.Add(new() { AssessmentId = assessmentId.Value, VersionNumber = assessment.VersionNumber,
            EventType = existing is null ? "ArtifactCollectionRequirementMaterialized" : "ArtifactCollectionRequirementAdvanced",
            ChangedByUserId = actor.UserId!.Value,
            ActorOrganizationId = actor.ActorOrganizationId, TargetOrganizationId = target, AccessPath = actor.AccessPath,
            Designation = actor.Designation, AccessGrantId = actor.AccessGrantId, SnapshotJson = JsonSerializer.Serialize(new {
                artifactId, requirement.Id, requirement.ArtifactDefinitionId, requirement.ArtifactDefinitionVersionId,
                requirement.ArtimationDefinitionId, requirement.ArtimationVersionId, objectiveIds = nodeIds, previousPins }) });
        // Canonical binding reads persisted requirements. This remains inside the admission's owned transaction;
        // every subsequent binding/runtime failure rolls the entire requirement and job operation back.
        await db.SaveChangesAsync(ct);
    }
}
