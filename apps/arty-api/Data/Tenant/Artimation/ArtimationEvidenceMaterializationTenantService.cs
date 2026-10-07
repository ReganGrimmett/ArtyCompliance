using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class
    ArtimationEvidenceMaterializationTenantService
{
    private readonly TenantDbContext _db;
    private readonly IArtifactObjectStorage _storage;
    private readonly IArtifactUploadTenantServiceFactory? _uploads;

    public ArtimationEvidenceMaterializationTenantService(
        TenantDbContext db,
        IArtifactObjectStorage storage, IArtifactUploadTenantServiceFactory? uploads = null)
    {
        _uploads = uploads;
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));

        _storage =
            storage ??
            throw new ArgumentNullException(
                nameof(storage));
    }

    private ArtifactUploadTenantService CreateUploader() =>
        _uploads?.Create(_db) ?? throw new ArtifactObjectStorageUnavailableException("Atomic pinned Artifact upload admission is unavailable.");
    public async Task<
        ArtimationEvidenceMaterializationState>
        PrepareAsync(PrepareArtimationEvidenceCommand command, CancellationToken cancellationToken = default) =>
        await PrepareCoreAsync(command, false, cancellationToken);

    internal Task<ArtimationEvidenceMaterializationState> PrepareStagedAsync(PrepareArtimationEvidenceCommand command, CancellationToken ct) =>
        PrepareCoreAsync(command, true, ct);

    private async Task<ArtimationEvidenceMaterializationState> PrepareCoreAsync(
        PrepareArtimationEvidenceCommand command, bool staged, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.JobId ==
                Guid.Empty ||
            command.AttemptId ==
                Guid.Empty)
        {
            throw BadRequest(
                "artimation.evidence.identity_invalid",
                "Target Organization, job, and attempt identities are required.");
        }

        var outputs =
            ArtimationEvidenceRules.NormalizeOutputs(
                command.Outputs);

        var manifestFingerprint =
            ArtimationEvidenceRules
                .ComputeManifestFingerprint(
                    outputs);

        var job =
            await _db.ArtimationJobs
                .Include(x => x.ExecutionBinding)
                .Include(x => x.Attempts)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            command.JobId &&
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken) ??
            throw NotFound(
                "artimation.evidence.job_not_found",
                "Artimation job was not found.");

        if (!string.Equals(
                job.State,
                ArtimationJobStates.Succeeded,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.evidence.job_not_succeeded",
                "Only a successful terminal Artimation job can materialize evidence.");
        }

        var attempt =
            job.Attempts.SingleOrDefault(
                x =>
                    x.Id ==
                    command.AttemptId) ??
            throw NotFound(
                "artimation.evidence.attempt_not_found",
                "Artimation job attempt was not found.");

        if (!string.Equals(
                attempt.State,
                ArtimationAttemptStates.Succeeded,
                StringComparison.Ordinal) ||
            !attempt.CompletedAtUtc.HasValue ||
            !job.CompletedAtUtc.HasValue)
        {
            throw Conflict(
                "artimation.evidence.attempt_not_succeeded",
                "Only the successful completed Artimation attempt can materialize evidence.");
        }

        var binding =
            job.ExecutionBinding;

        ValidateActor(
            command.Actor,
            binding);

        if (
            binding.TargetOrganizationId !=
                command.TargetOrganizationId ||
            job.ExecutionId !=
                binding.ExecutionId ||
            job.ExecutionBindingId !=
                binding.Id)
        {
            throw Conflict(
                "artimation.evidence.execution_binding_mismatch",
                "Job execution identity no longer matches its immutable Artimation execution binding.");
        }

        var originArtifactId = await ArtifactArtimationOriginAuthority.RequireAsync(_db, command.TargetOrganizationId,
            binding.ArtifactDefinitionId, binding.AssessmentId, cancellationToken, fence: staged);
        if (!binding.AssessmentId.HasValue && !originArtifactId.HasValue)
            throw Conflict("artimation.evidence.assessment_required", "An Assessment requirement or immutable originating Artifact is required.");
        if (originArtifactId.HasValue && !staged)
            throw Conflict("artimation.evidence.verified_receipt_required", "Artifact-originated evidence requires verified successful invocation receipts.");
        var assessmentId = binding.AssessmentId;
        var existing =
            await _db
                .ArtimationEvidenceMaterializations
                .SingleOrDefaultAsync(
                    x =>
                        x.JobId ==
                            job.Id,
                    cancellationToken);

        if (existing is not null)
        {
            if (
                existing.OriginArtifactId != originArtifactId ||
                existing.AssessmentId != assessmentId ||
                existing.AttemptId !=
                    attempt.Id ||
                !string.Equals(
                    existing.OutputManifestFingerprint,
                    manifestFingerprint,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "artimation.evidence.idempotency_conflict",
                    "The Artimation job already has a different evidence materialization contract.");
            }

            if (!staged) await EnsureUploadSessionsAsync(
                existing,
                command.Actor,
                cancellationToken);

            return await StateAsync(
                existing.Id,
                cancellationToken);
        }

        AssessmentArtifactRequirement? requirement = null;
        if (assessmentId.HasValue)
        {
            requirement = await _db.AssessmentArtifactRequirements.SingleOrDefaultAsync(x => x.AssessmentId == assessmentId &&
                x.ArtifactDefinitionId == binding.ArtifactDefinitionId && x.ArtifactDefinitionVersionId == binding.ArtifactDefinitionVersionId &&
                x.ArtimationDefinitionId == binding.ArtimationDefinitionId && x.ArtimationVersionId == binding.ArtimationVersionId, cancellationToken)
                ?? throw Conflict("artimation.evidence.requirement_not_materialized", "The Assessment does not contain the exact immutable execution requirement.");
        }
        var definitionVersion =
            await _db.ArtifactDefinitionVersions
                .Include(x => x.FrameworkMappings)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            binding.ArtifactDefinitionVersionId &&
                        x.ArtifactDefinitionId ==
                            binding.ArtifactDefinitionId,
                    cancellationToken) ??
            throw Conflict(
                "artimation.evidence.definition_version_not_found",
                "The exact bound Artifact Definition version is unavailable.");

        if (!string.Equals(
                definitionVersion.Fingerprint,
                binding.ArtifactDefinitionFingerprint,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.evidence.definition_fingerprint_mismatch",
                "Artifact Definition fingerprint no longer matches the immutable execution binding.");
        }

        var mappingFingerprint =
            ComputeMappingFingerprint(
                definitionVersion,
                binding.FrameworkVersionId);

        if (!string.Equals(
                mappingFingerprint,
                binding.ArtifactMappingFingerprint,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.evidence.mapping_fingerprint_mismatch",
                "Artifact mapping fingerprint no longer matches the immutable execution binding.");
        }

        var resolvedMappings = requirement is null ? new List<AssessmentArtifactRequirementControlBinding>() :
            await _db.Set<AssessmentArtifactRequirementControlBinding>().AsNoTracking().Where(x => x.AssessmentId == assessmentId &&
                x.AssessmentArtifactRequirementId == requirement.Id && x.ArtifactDefinitionVersionId == binding.ArtifactDefinitionVersionId)
                .OrderBy(x => x.AssessmentFrameworkNodeId).ToListAsync(cancellationToken);
        if (requirement is not null && resolvedMappings.Count == 0)
            throw Conflict("artimation.evidence.resolved_mapping_missing", "The Assessment requirement has no resolved Objective/SubObjective associations.");
        // An originating Artifact keeps one collection sequence across Organization and Assessment invocations.
        var requirementId = requirement?.Id;
        var previous = originArtifactId.HasValue ? _db.ArtimationEvidenceMaterializations.Where(x => x.OriginArtifactId == originArtifactId) :
            _db.ArtimationEvidenceMaterializations.Where(x => x.AssessmentArtifactRequirementId == requirementId);
        var collectionVersionNumber = checked((await previous.MaxAsync(x => (int?)x.CollectionVersionNumber, cancellationToken) ?? 0) + 1);
        var materialization =
            new ArtimationEvidenceMaterialization
            {
                JobId =
                    job.Id,

                AttemptId =
                    attempt.Id,

                ExecutionBindingId =
                    binding.Id,

                ExecutionId =
                    binding.ExecutionId,

                CorrelationId =
                    binding.CorrelationId,

                JobIdempotencyKey =
                    job.IdempotencyKey,

                AttemptNumber =
                    attempt.AttemptNumber,

                RequestedByUserId =
                    binding.RequestedByUserId,

                ActorOrganizationId =
                    binding.ActorOrganizationId,

                TargetOrganizationId =
                    binding.TargetOrganizationId,

                AccessPath =
                    binding.AccessPath,

                Designation =
                    binding.Designation,

                AccessGrantId =
                    binding.AccessGrantId,

                AssessmentId =
                    assessmentId,

                AssessmentArtifactRequirementId =
                    requirement?.Id,

                OriginArtifactId = originArtifactId,

                FrameworkId =
                    binding.FrameworkId,

                FrameworkVersionId =
                    binding.FrameworkVersionId,

                ArtifactDefinitionId =
                    binding.ArtifactDefinitionId,

                ArtifactDefinitionVersionId =
                    binding.ArtifactDefinitionVersionId,

                ArtifactDefinitionFingerprint =
                    binding.ArtifactDefinitionFingerprint,

                ArtifactMappingFingerprint =
                    binding.ArtifactMappingFingerprint,

                ArtimationDefinitionId =
                    binding.ArtimationDefinitionId,

                ArtimationVersionId =
                    binding.ArtimationVersionId,

                RecipeFingerprint =
                    binding.RecipeFingerprint,

                RecipeSourceType =
                    binding.RecipeSourceType,

                RecipeOwnerOrganizationId =
                    binding.RecipeOwnerOrganizationId,

                ConnectionId =
                    binding.ConnectionId,

                ConnectionVersionId =
                    binding.ConnectionVersionId,

                ConnectionFingerprint =
                    binding.ConnectionFingerprint,

                DestinationProfileFingerprint =
                    binding.DestinationProfileFingerprint,

                CloudEnvironment =
                    binding.CloudEnvironment,

                RunnerType =
                    binding.RunnerType,

                RunnerInstanceId =
                    attempt.RunnerInstanceId,

                RunnerApplicationVersion =
                    attempt.RunnerApplicationVersion,

                RunnerBuildSha256 =
                    attempt.RunnerBuildSha256,

                CollectionVersionNumber =
                    collectionVersionNumber,

                OutputManifestFingerprint =
                    manifestFingerprint,

                State =
                    ArtimationEvidenceMaterializationStates.Preparing,

                OutputCount =
                    outputs.Count,

                CompletedOutputCount =
                    0,

                AuthorizedAtUtc =
                    binding.AuthorizedAtUtc,

                QueuedAtUtc =
                    job.QueuedAtUtc,

                ExecutionStartedAtUtc =
                    attempt.StartedAtUtc ??
                    job.StartedAtUtc,

                ExecutionCompletedAtUtc =
                    attempt.CompletedAtUtc.Value,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.ArtimationEvidenceMaterializations.Add(
            materialization);

        foreach (var resolved in resolvedMappings)
        {
            _db.ArtimationEvidenceMappingSnapshots.Add(
                new ArtimationEvidenceMappingSnapshot
                {
                    MaterializationId =
                        materialization.Id,

                    SourceRequirementControlBindingId =
                        resolved.Id,

                    AssessmentFrameworkNodeId =
                        resolved.AssessmentFrameworkNodeId,

                    FrameworkVersionIdSnapshot =
                        resolved.FrameworkVersionIdSnapshot,

                    LogicalNodeIdSnapshot =
                        resolved.LogicalNodeIdSnapshot,

                    NodeKeySnapshot =
                        resolved.NodeKeySnapshot,

                    CodeSnapshot =
                        resolved.CodeSnapshot,

                    TitleSnapshot =
                        resolved.TitleSnapshot,

                    CreatedAtUtc =
                        DateTime.UtcNow
                });
        }

        foreach (var descriptor in outputs)
        {
            var artifactId =
                await ResolveArtifactIdAsync(
                    requirement, originArtifactId, assessmentId,
                    descriptor,
                    cancellationToken);

            if (!artifactId.HasValue)
            {
                var artifact =
                    new Artifact
                    {
                        AssessmentId =
                            assessmentId,

                        Name =
                            BuildArtifactName(
                                requirement?.Name ?? definitionVersion.Name,
                                staged ? descriptor with { OutputKey = descriptor.FileName } : descriptor),

                        Description =
                            "Artimation-generated evidence.",

                        Status =
                            ArtifactLifecycleStates.Pending,

                        IsDeleted =
                            false,

                        CreatedAtUtc =
                            DateTime.UtcNow,

                        UpdatedAtUtc =
                            DateTime.UtcNow,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    };

                if (staged)
                {
                    artifact.OwnerOrganizationId = binding.TargetOrganizationId;
                    artifact.OwnershipKind = "Organization";
                    artifact.ArtifactDefinitionId = binding.ArtifactDefinitionId;
                    artifact.ArtifactDefinitionVersionId = binding.ArtifactDefinitionVersionId;
                    artifact.ArtifactType = definitionVersion.ArtifactType;
                    artifact.CollectionMethod = ArtifactCollectionMethods.Automatic;
                    artifact.SourceType = "Artimation";
                }
                _db.Artifacts.Add(artifact);

                artifactId =
                    artifact.Id;
            }

            _db.ArtimationEvidenceOutputs.Add(
                new ArtimationEvidenceOutput
                {
                    MaterializationId =
                        materialization.Id,

                    OutputKey =
                        descriptor.OutputKey,

                    Kind =
                        descriptor.Kind,

                    IsPrimary =
                        descriptor.IsPrimary,

                    ArtifactId =
                        artifactId.Value,

                    FileName =
                        descriptor.FileName,

                    ContentType =
                        descriptor.ContentType,

                    ExpectedBytes =
                        descriptor.FileSizeBytes,

                    ExpectedSha256 =
                        descriptor.Sha256Hex,

                    ObservedAtUtc =
                        descriptor.ObservedAtUtc,

                    SourceMetadataJson =
                        descriptor.SourceMetadataJson,

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });
        }

        AddAudit(
            binding,
            "artimation.evidence.materialization_prepared",
            new
            {
                MaterializationId =
                    materialization.Id,
                materialization.CollectionVersionNumber,
                materialization.OriginArtifactId,
                materialization.OutputCount,
                materialization.OutputManifestFingerprint,
                ResolvedMappingCount =
                    resolvedMappings.Count
            });

        await SaveAsync(cancellationToken);

        if (!staged) await EnsureUploadSessionsAsync(
            materialization,
            command.Actor,
            cancellationToken);

        return await StateAsync(
            materialization.Id,
            cancellationToken);
    }

    public async Task<ArtimationEvidenceMaterializationState?> GetOptionalByJobAsync(Guid target, Guid job, CancellationToken ct = default, Guid? assessmentScopeId = null)
    {
        if (!await _db.ArtimationJobs.AsNoTracking().AnyAsync(x => x.Id == job && x.TargetOrganizationId == target &&
            (!assessmentScopeId.HasValue || x.AssessmentId == assessmentScopeId), ct))
            throw NotFound("artimation.evidence.not_found", "Artimation execution was not found in this scope.");
        if (!await _db.ArtimationEvidenceMaterializations.AsNoTracking().AnyAsync(x => x.JobId == job && x.TargetOrganizationId == target &&
            (!assessmentScopeId.HasValue || x.AssessmentId == assessmentScopeId), ct)) return null;
        return await GetByJobAsync(target, job, ct, assessmentScopeId);
    }
    public async Task<
        ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            AuthorizeArtimationEvidencePartCommand command,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveOutputAsync(
                command.TargetOrganizationId,
                command.MaterializationId,
                command.OutputId,
                command.Actor,
                cancellationToken);

        if (!resolved.Output.UploadSessionId.HasValue)
        {
            throw Conflict(
                "artimation.evidence.upload_not_prepared",
                "Evidence output does not have a prepared upload session.");
        }

        var uploader =
            CreateUploader();

        return await uploader.AuthorizePartAsync(
            new AuthorizeArtifactUploadPartCommand(
                command.TargetOrganizationId,
                resolved.Materialization.AssessmentId,
                resolved.Output.ArtifactId,
                resolved.Output.UploadSessionId.Value,
                command.PartNumber,
                command.Actor),
            cancellationToken);
    }

    public async Task<ArtimationEvidenceOutputState>
        RecordPartAsync(
            RecordArtimationEvidencePartCommand command,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveOutputAsync(
                command.TargetOrganizationId,
                command.MaterializationId,
                command.OutputId,
                command.Actor,
                cancellationToken);

        if (!resolved.Output.UploadSessionId.HasValue)
        {
            throw Conflict(
                "artimation.evidence.upload_not_prepared",
                "Evidence output does not have a prepared upload session.");
        }

        if (resolved.Output.ArtifactVersionId.HasValue)
        {
            return await OutputStateAsync(
                resolved.Output,
                cancellationToken);
        }

        var uploader =
            CreateUploader();

        await uploader.RecordPartAsync(
            new RecordArtifactUploadPartCommand(
                command.TargetOrganizationId,
                resolved.Materialization.AssessmentId,
                resolved.Output.ArtifactId,
                resolved.Output.UploadSessionId.Value,
                command.PartNumber,
                command.Bytes,
                command.Sha256,
                command.ProviderETag,
                command.Actor),
            cancellationToken);

        return await OutputStateAsync(
            resolved.Output,
            cancellationToken);
    }

    public async Task<
        ArtimationEvidenceMaterializationState>
        CompleteOutputAsync(
            CompleteArtimationEvidenceOutputCommand command,
            CancellationToken cancellationToken = default)
    {
        var resolved =
            await ResolveOutputAsync(
                command.TargetOrganizationId,
                command.MaterializationId,
                command.OutputId,
                command.Actor,
                cancellationToken);

        var materialization =
            resolved.Materialization;

        var output =
            resolved.Output;

        if (output.ArtifactVersionId.HasValue)
        {
            return await StateAsync(
                materialization.Id,
                cancellationToken);
        }

        if (!output.UploadSessionId.HasValue)
        {
            throw Conflict(
                "artimation.evidence.upload_not_prepared",
                "Evidence output does not have a prepared upload session.");
        }

        var uploader =
            CreateUploader();

        var completion =
            await uploader.CompleteAsync(
                new CompleteArtifactUploadCommand(
                    command.TargetOrganizationId,
                    materialization.AssessmentId,
                    output.ArtifactId,
                    output.UploadSessionId.Value,
                    command.ExpectedUploadConcurrencyToken,
                    command.Actor),
                cancellationToken);

        // Admission owns its unit of work. An uncertain or denied attempt may detach
        // prior reads, so reacquire authorized persisted associations after completion.
        resolved = await ResolveOutputAsync(command.TargetOrganizationId, command.MaterializationId,
            command.OutputId, command.Actor, cancellationToken);
        materialization = resolved.Materialization;
        output = resolved.Output;
        if (output.ArtifactVersionId.HasValue)
        {
            if (output.ArtifactVersionId != completion.ArtifactVersionId)
                throw Conflict("artimation.evidence.completed_version_invalid", "Evidence output was associated with a different version.");
            return await StateAsync(materialization.Id, cancellationToken);
        }

        var version =
            await _db.ArtifactVersions
                .SingleAsync(
                    x =>
                        x.Id ==
                            completion.ArtifactVersionId,
                    cancellationToken);

        var releaseSettings =
            await _db.Set<ArtifactEvidenceGovernanceSettings>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == ArtifactEvidenceGovernanceSettings.SingletonId,
                    cancellationToken);

        var immediateReleaseApplied = false;
        if (
            releaseSettings is not null &&
            !releaseSettings.HoldArtimationEvidenceForSecurityClearance &&
            string.Equals(
                version.StorageState,
                ArtifactStorageStates.Quarantined,
                StringComparison.Ordinal)
        )
        {
            if (
                releaseSettings.DefaultRetentionDays.HasValue &&
                (releaseSettings.DefaultRetentionDays.Value <= 0 ||
                 releaseSettings.DefaultRetentionDays.Value > 36500)
            )
            {
                throw Conflict(
                    "artimation.evidence.release_policy_invalid",
                    "The saved evidence release policy is invalid.");
            }

            var releasedAtUtc = DateTime.UtcNow;
            var scan = await _db.ArtifactMalwareScans.SingleAsync(
                x => x.ArtifactVersionId == version.Id && x.AttemptNumber == 1,
                cancellationToken);
            var files = await _db.ArtifactFiles
                .Where(x => x.ArtifactVersionId == version.Id)
                .ToArrayAsync(cancellationToken);
            version.StorageState = ArtifactStorageStates.Released;
            foreach (var file in files)
                file.StorageState = ArtifactStorageStates.Released;
            scan.ReleaseGateRequired = false;
            scan.ConcurrencyToken = Guid.NewGuid();
            immediateReleaseApplied = true;
            _db.ArtifactStorageStateTransitions.Add(new ArtifactStorageStateTransition
            {
                OrganizationId = command.TargetOrganizationId,
                AssessmentId = materialization.AssessmentId,
                ArtifactId = version.ArtifactId,
                ArtifactVersionId = version.Id,
                ArtifactMalwareScanId = scan.Id,
                FromState = ArtifactStorageStates.Quarantined,
                ToState = ArtifactStorageStates.Released,
                ReasonCode = "artimation_admin_immediate_release",
                UserId = command.Actor.UserId,
                ActorOrganizationId = command.Actor.ActorOrganizationId,
                AccessPath = command.Actor.AccessPath,
                Designation = command.Actor.Designation,
                AccessGrantId = command.Actor.AccessGrantId,
                MetadataJson = System.Text.Json.JsonSerializer.Serialize(new { SecurityClearanceRequired = false }),
                OccurredAtUtc = releasedAtUtc
            });
            _db.Set<ArtifactEvidenceRetentionPolicy>().Add(new ArtifactEvidenceRetentionPolicy
            {
                AssessmentId = materialization.AssessmentId,
                ArtifactId = version.ArtifactId,
                ArtifactVersionId = version.Id,
                RetainUntilUtc = releaseSettings.DefaultRetentionDays.HasValue
                    ? releasedAtUtc.AddDays(releaseSettings.DefaultRetentionDays.Value)
                    : null,
                LegalHold = false,
                UpdatedByUserId = command.Actor.UserId,
                UpdatedAtUtc = releasedAtUtc,
                ConcurrencyToken = Guid.NewGuid()
            });
            _db.ArtifactLifecycleEvents.Add(new ArtifactLifecycleEvent
            {
                AssessmentId = materialization.AssessmentId,
                ArtifactId = version.ArtifactId,
                ArtifactVersionId = version.Id,
                EventType = "artifact.artimation.released",
                NewState = ArtifactStorageStates.Released,
                UserId = command.Actor.UserId,
                ActorOrganizationId = command.Actor.ActorOrganizationId,
                AccessPath = command.Actor.AccessPath,
                Designation = command.Actor.Designation,
                AccessGrantId = command.Actor.AccessGrantId,
                MetadataJson = System.Text.Json.JsonSerializer.Serialize(new { SecurityClearanceRequired = false }),
                OccurredAtUtc = releasedAtUtc
            });
        }

        var latestScan = await _db.ArtifactMalwareScans
            .AsNoTracking()
            .Where(x => x.ArtifactVersionId == version.Id)
            .OrderByDescending(x => x.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken);
        var storageStateAccepted =
            string.Equals(version.StorageState, ArtifactStorageStates.Quarantined, StringComparison.Ordinal) ||
            string.Equals(version.StorageState, ArtifactStorageStates.Released, StringComparison.Ordinal) &&
                (immediateReleaseApplied || latestScan is not null && !latestScan.ReleaseGateRequired);

        if (
            version.ArtifactId !=
                output.ArtifactId ||
            version.FileSizeBytes !=
                output.ExpectedBytes ||
            !string.Equals(
                version.Sha256Hash,
                output.ExpectedSha256,
                StringComparison.OrdinalIgnoreCase) ||
            !storageStateAccepted)
        {
            throw Conflict(
                "artimation.evidence.completed_version_invalid",
                "Materialized Artifact version does not match the exact Artimation evidence output contract.");
        }

        return await AssociateVersionAsync(materialization, output, version, cancellationToken);
    }

    private async Task<ArtimationEvidenceMaterializationState> AssociateVersionAsync(ArtimationEvidenceMaterialization materialization,
        ArtimationEvidenceOutput output, ArtifactVersion version, CancellationToken cancellationToken)
    {
        version.EvidenceObservedAtUtc =
            output.ObservedAtUtc;

        output.ArtifactVersionId =
            version.Id;

        output.CompletedAtUtc =
            DateTime.UtcNow;

        output.ConcurrencyToken =
            Guid.NewGuid();

        var completedOutputIds =
            await _db.ArtimationEvidenceOutputs
                .AsNoTracking()
                .Where(
                    x =>
                        x.MaterializationId ==
                            materialization.Id &&
                        x.ArtifactVersionId !=
                            null)
                .Select(x => x.Id)
                .ToListAsync(
                    cancellationToken);

        var completedCount =
            completedOutputIds.Contains(
                output.Id)
                ? completedOutputIds.Count
                : checked(
                    completedOutputIds.Count + 1);

        materialization.CompletedOutputCount =
            Math.Min(
                completedCount,
                materialization.OutputCount);

        materialization.UpdatedAtUtc =
            DateTime.UtcNow;

        materialization.ConcurrencyToken =
            Guid.NewGuid();

        if (
            materialization.CompletedOutputCount ==
            materialization.OutputCount)
        {
            var primary =
                await _db.ArtimationEvidenceOutputs
                    .SingleAsync(
                        x =>
                            x.MaterializationId ==
                                materialization.Id &&
                            x.IsPrimary,
                        cancellationToken);

            if (materialization.OriginArtifactId is { } origin && primary.ArtifactId != origin)
                throw Conflict("artimation.evidence.primary_artifact_conflict", "Evidence must return to its immutable originating Artifact.");
            if (materialization.AssessmentArtifactRequirementId is { } requirementId)
            {
                var requirement = await _db.AssessmentArtifactRequirements.SingleAsync(x => x.Id == requirementId &&
                    x.AssessmentId == materialization.AssessmentId, cancellationToken);
                if (requirement.ArtifactId.HasValue && requirement.ArtifactId != primary.ArtifactId)
                    throw Conflict("artimation.evidence.primary_artifact_conflict", "The Assessment requirement is already bound to another Artifact.");
                requirement.ArtifactId = primary.ArtifactId;
                requirement.Status = AssessmentArtifactRequirementStatuses.Pending;
                requirement.SatisfiedAtUtc = null;
                requirement.UpdatedAtUtc = DateTime.UtcNow;
                requirement.ConcurrencyToken = Guid.NewGuid();
            }
            materialization.State =
                ArtimationEvidenceMaterializationStates.Quarantined;

            materialization.CompletedAtUtc =
                DateTime.UtcNow;

            AddAudit(
                materialization,
                "artimation.evidence.materialized",
                new
                {
                    MaterializationId =
                        materialization.Id,
                    materialization.CollectionVersionNumber,
                    materialization.OutputCount,
                    PrimaryArtifactId =
                        primary.ArtifactId,
                    PrimaryArtifactVersionId =
                        output.IsPrimary
                            ? version.Id
                            : primary.ArtifactVersionId
                });
        }

        await SaveAsync(cancellationToken);

        return await StateAsync(
            materialization.Id,
            cancellationToken);
    }

    public async Task<
        ArtimationEvidenceMaterializationState>
        GetByJobAsync(
            Guid targetOrganizationId,
            Guid jobId,
            CancellationToken cancellationToken = default, Guid? assessmentScopeId = null)
    {
        var id =
            await _db
                .ArtimationEvidenceMaterializations
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.JobId == jobId && (!assessmentScopeId.HasValue || x.AssessmentId == assessmentScopeId))
                .Select(x => (Guid?)x.Id)
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (!id.HasValue)
        {
            throw NotFound(
                "artimation.evidence.not_found",
                "Artimation evidence materialization was not found.");
        }

        return await StateAsync(
            id.Value,
            cancellationToken);
    }

    private async Task EnsureUploadSessionsAsync(
        ArtimationEvidenceMaterialization materialization,
        DefinitionActorContext actor,
        CancellationToken cancellationToken)
    {
        var outputs =
            await _db.ArtimationEvidenceOutputs
                .Where(
                    x =>
                        x.MaterializationId ==
                            materialization.Id)
                .OrderBy(x => x.OutputKey)
                .ToListAsync(
                    cancellationToken);

        var uploader =
            CreateUploader();

        foreach (var output in outputs)
        {
            if (
                output.UploadSessionId.HasValue ||
                output.ArtifactVersionId.HasValue)
            {
                continue;
            }

            var recoverable =
                await _db.ArtifactUploadSessions
                    .Where(
                        x =>
                            x.OrganizationId ==
                                materialization
                                    .TargetOrganizationId &&
                            x.AssessmentId ==
                                materialization.AssessmentId &&
                            x.ArtifactId ==
                                output.ArtifactId &&
                            x.BatchId ==
                                materialization.Id &&
                            x.OriginalFileName ==
                                output.FileName &&
                            x.ExpectedBytes ==
                                output.ExpectedBytes &&
                            x.ExpectedSha256 ==
                                output.ExpectedSha256 &&
                            (
                                x.Status ==
                                    ArtifactUploadSessionStates.Created ||
                                x.Status ==
                                    ArtifactUploadSessionStates.Uploading ||
                                x.Status ==
                                    ArtifactUploadSessionStates.Completing ||
                                x.Status ==
                                    ArtifactUploadSessionStates.Quarantined
                            ))
                    .OrderByDescending(
                        x => x.CreatedAtUtc)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (recoverable is not null)
            {
                output.UploadSessionId =
                    recoverable.Id;

                output.ArtifactVersionId =
                    recoverable.ArtifactVersionId;

                output.CompletedAtUtc =
                    recoverable.ArtifactVersionId
                        .HasValue
                            ? recoverable.CompletedAtUtc
                            : null;

                output.ConcurrencyToken =
                    Guid.NewGuid();

                await SaveAsync(cancellationToken);
                continue;
            }

            var session =
                await uploader.StartAsync(
                    new StartArtifactUploadCommand(
                        materialization
                            .TargetOrganizationId,
                        materialization.AssessmentId,
                        output.ArtifactId,
                        output.Id,
                        materialization.Id,
                        output.FileName,
                        output.ContentType,
                        output.ExpectedBytes,
                        output.ExpectedSha256,
                        actor),
                    cancellationToken);

            output.UploadSessionId =
                session.UploadSessionId;

            output.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);
        }

        if (
            materialization.State ==
            ArtimationEvidenceMaterializationStates.Preparing &&
            outputs.All(
                x =>
                    x.UploadSessionId.HasValue ||
                    x.ArtifactVersionId.HasValue))
        {
            materialization.State =
                ArtimationEvidenceMaterializationStates.Uploading;

            materialization.UpdatedAtUtc =
                DateTime.UtcNow;

            materialization.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                cancellationToken);
        }
    }

    private async Task<Guid?> ResolveArtifactIdAsync(AssessmentArtifactRequirement? requirement, Guid? origin, Guid? assessment,
        ArtimationEvidenceOutputDescriptor descriptor, CancellationToken ct)
    {
        if (descriptor.IsPrimary && origin.HasValue) return origin;
        if (descriptor.IsPrimary && requirement?.ArtifactId is { } primary)
        {
            if (!await _db.Artifacts.AnyAsync(x => x.Id == primary && x.AssessmentId == requirement.AssessmentId && !x.IsDeleted, ct))
                throw Conflict("artimation.evidence.primary_artifact_missing", "The canonical requirement Artifact is unavailable.");
            return primary;
        }
        var requirementId = requirement?.Id;
        return await (from output in _db.ArtimationEvidenceOutputs
            join materialization in _db.ArtimationEvidenceMaterializations on output.MaterializationId equals materialization.Id
            where (origin.HasValue ? materialization.OriginArtifactId == origin && materialization.AssessmentId == assessment :
                materialization.AssessmentArtifactRequirementId == requirementId) && output.OutputKey == descriptor.OutputKey && output.ArtifactVersionId != null
            orderby materialization.CollectionVersionNumber descending select (Guid?)output.ArtifactId).FirstOrDefaultAsync(ct);
    }
    private async Task<
        (ArtimationEvidenceMaterialization Materialization,
         ArtimationEvidenceOutput Output)>
        ResolveOutputAsync(
            Guid targetOrganizationId,
            Guid materializationId,
            Guid outputId,
            DefinitionActorContext actor,
            CancellationToken cancellationToken)
    {
        var materialization =
            await _db
                .ArtimationEvidenceMaterializations
                .Include(x => x.ExecutionBinding)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            materializationId &&
                        x.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken) ??
            throw NotFound(
                "artimation.evidence.not_found",
                "Artimation evidence materialization was not found.");

        ValidateActor(
            actor,
            materialization.ExecutionBinding);

        var output =
            await _db.ArtimationEvidenceOutputs
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            outputId &&
                        x.MaterializationId ==
                            materialization.Id,
                    cancellationToken) ??
            throw NotFound(
                "artimation.evidence.output_not_found",
                "Artimation evidence output was not found.");

        return (
            materialization,
            output);
    }

    private async Task<
        ArtimationEvidenceMaterializationState>
        StateAsync(
            Guid materializationId,
            CancellationToken cancellationToken)
    {
        var materialization =
            await _db
                .ArtimationEvidenceMaterializations
                .AsNoTracking()
                .SingleAsync(
                    x =>
                        x.Id ==
                            materializationId,
                    cancellationToken);

        var outputs =
            await _db.ArtimationEvidenceOutputs
                .AsNoTracking()
                .Where(
                    x =>
                        x.MaterializationId ==
                            materializationId)
                .OrderByDescending(x => x.IsPrimary)
                .ThenBy(x => x.OutputKey)
                .ToListAsync(
                    cancellationToken);

        var uploadIds =
            outputs
                .Where(
                    x => x.UploadSessionId.HasValue)
                .Select(
                    x => x.UploadSessionId!.Value)
                .ToArray();

        var uploadSessions =
            await _db.ArtifactUploadSessions
                .Include(x => x.Parts)
                .AsNoTracking()
                .Where(
                    x => uploadIds.Contains(x.Id))
                .ToDictionaryAsync(
                    x => x.Id,
                    cancellationToken);

        var mappings =
            await _db
                .ArtimationEvidenceMappingSnapshots
                .AsNoTracking()
                .Where(
                    x =>
                        x.MaterializationId ==
                            materializationId)
                .OrderBy(x => x.CodeSnapshot)
                .ThenBy(x => x.NodeKeySnapshot)
                .Select(
                    x =>
                        new ArtimationEvidenceMappingState(
                            x.AssessmentFrameworkNodeId,
                            x.FrameworkVersionIdSnapshot,
                            x.LogicalNodeIdSnapshot,
                            x.NodeKeySnapshot,
                            x.CodeSnapshot,
                            x.TitleSnapshot))
                .ToListAsync(
                    cancellationToken);

        var outputStates =
            outputs
                .Select(
                    output =>
                    {
                        ArtifactUploadSession?
                            session =
                                null;

                        if (
                            output.UploadSessionId
                                .HasValue)
                        {
                            uploadSessions.TryGetValue(
                                output.UploadSessionId
                                    .Value,
                                out session);
                        }

                        return
                            new ArtimationEvidenceOutputState(
                                output.Id,
                                output.OutputKey,
                                output.Kind,
                                output.IsPrimary,
                                output.ArtifactId,
                                output.ArtifactVersionId,
                                output.UploadSessionId,
                                output.FileName,
                                output.ContentType,
                                output.ExpectedBytes,
                                output.ExpectedSha256,
                                output.ObservedAtUtc,
                                session?.PartCount,
                                session?.Parts.Count,
                                session?.ExpiresAtUtc,
                                session?.ConcurrencyToken,
                                output.CompletedAtUtc);
                    })
                .ToArray();

        return
            new ArtimationEvidenceMaterializationState(
                materialization.Id,
                materialization.JobId,
                materialization.AttemptId,
                materialization.ExecutionId,
                materialization.CorrelationId,
                materialization.TargetOrganizationId,
                materialization.AssessmentId,
                materialization
                    .AssessmentArtifactRequirementId,
                materialization.ArtifactDefinitionId,
                materialization
                    .ArtifactDefinitionVersionId,
                materialization.ArtimationDefinitionId,
                materialization.ArtimationVersionId,
                materialization.ConnectionId,
                materialization.ConnectionVersionId,
                materialization.RunnerInstanceId,
                materialization.RunnerType,
                materialization.RunnerApplicationVersion,
                materialization.RunnerBuildSha256,
                materialization.CollectionVersionNumber,
                materialization.OutputManifestFingerprint,
                materialization.ArtifactMappingFingerprint,
                materialization.State,
                materialization.OutputCount,
                materialization.CompletedOutputCount,
                materialization.AuthorizedAtUtc,
                materialization.ExecutionStartedAtUtc,
                materialization.ExecutionCompletedAtUtc,
                materialization.CreatedAtUtc,
                materialization.CompletedAtUtc,
                materialization.ConcurrencyToken,
                outputStates,
                mappings) { OriginArtifactId = materialization.OriginArtifactId };
    }

    private async Task<ArtimationEvidenceOutputState>
        OutputStateAsync(
            ArtimationEvidenceOutput output,
            CancellationToken cancellationToken)
    {
        ArtifactUploadSession? session =
            null;

        if (output.UploadSessionId.HasValue)
        {
            session =
                await _db.ArtifactUploadSessions
                    .Include(x => x.Parts)
                    .AsNoTracking()
                    .SingleAsync(
                        x =>
                            x.Id ==
                                output.UploadSessionId.Value,
                        cancellationToken);
        }

        return
            new ArtimationEvidenceOutputState(
                output.Id,
                output.OutputKey,
                output.Kind,
                output.IsPrimary,
                output.ArtifactId,
                output.ArtifactVersionId,
                output.UploadSessionId,
                output.FileName,
                output.ContentType,
                output.ExpectedBytes,
                output.ExpectedSha256,
                output.ObservedAtUtc,
                session?.PartCount,
                session?.Parts.Count,
                session?.ExpiresAtUtc,
                session?.ConcurrencyToken,
                output.CompletedAtUtc);
    }

    private static string ComputeMappingFingerprint(
        ArtifactDefinitionVersion artifactVersion,
        Guid? frameworkVersionId)
    {
        var relevantMappings =
            artifactVersion
                .FrameworkMappings
                .Where(
                    mapping =>
                        !frameworkVersionId.HasValue ||
                        mapping.FrameworkVersionId ==
                            frameworkVersionId.Value)
                .OrderBy(mapping => mapping.Id)
                .Select(
                    mapping =>
                        new
                        {
                            mapping.Id,
                            mapping.FrameworkId,
                            mapping.FrameworkVersionId,
                            mapping.LogicalNodeId,
                            mapping.MappingScope
                        })
                .ToArray();

        return ArtimationFingerprint.ComputeObject(
            relevantMappings);
    }

    private static string BuildArtifactName(
        string requirementName,
        ArtimationEvidenceOutputDescriptor descriptor)
    {
        var value =
            descriptor.IsPrimary
                ? requirementName
                : $"{requirementName} - {descriptor.FileName}";

        value =
            value.Trim();

        return value.Length <= 250
            ? value
            : value[..250];
    }

    private void AddAudit(
        ArtimationExecutionBinding binding,
        string eventType,
        object metadata)
    {
        _db.ArtimationAuditEvents.Add(
            new ArtimationAuditEvent
            {
                EventType =
                    eventType,

                ArtimationDefinitionId =
                    binding.ArtimationDefinitionId,

                ArtimationVersionId =
                    binding.ArtimationVersionId,

                ConnectionId =
                    binding.ConnectionId,

                ConnectionVersionId =
                    binding.ConnectionVersionId,

                ExecutionBindingId =
                    binding.Id,

                AssessmentId =
                    binding.AssessmentId,

                UserId =
                    binding.RequestedByUserId,

                ActorOrganizationId =
                    binding.ActorOrganizationId,

                TargetOrganizationId =
                    binding.TargetOrganizationId,

                AccessPath =
                    binding.AccessPath,

                Designation =
                    binding.Designation,

                AccessGrantId =
                    binding.AccessGrantId,

                MetadataJson =
                    System.Text.Json.JsonSerializer
                        .Serialize(metadata),

                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private void AddAudit(
        ArtimationEvidenceMaterialization materialization,
        string eventType,
        object metadata)
    {
        _db.ArtimationAuditEvents.Add(
            new ArtimationAuditEvent
            {
                EventType =
                    eventType,

                ArtimationDefinitionId =
                    materialization
                        .ArtimationDefinitionId,

                ArtimationVersionId =
                    materialization
                        .ArtimationVersionId,

                ConnectionId =
                    materialization.ConnectionId,

                ConnectionVersionId =
                    materialization.ConnectionVersionId,

                ExecutionBindingId =
                    materialization.ExecutionBindingId,

                AssessmentId =
                    materialization.AssessmentId,

                UserId =
                    materialization.RequestedByUserId,

                ActorOrganizationId =
                    materialization.ActorOrganizationId,

                TargetOrganizationId =
                    materialization.TargetOrganizationId,

                AccessPath =
                    materialization.AccessPath,

                Designation =
                    materialization.Designation,

                AccessGrantId =
                    materialization.AccessGrantId,

                MetadataJson =
                    System.Text.Json.JsonSerializer
                        .Serialize(metadata),

                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private static void ValidateActor(
        DefinitionActorContext actor,
        ArtimationExecutionBinding binding)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value !=
                binding.RequestedByUserId ||
            actor.ActorOrganizationId !=
                binding.ActorOrganizationId ||
            !string.Equals(
                actor.AccessPath,
                binding.AccessPath,
                StringComparison.Ordinal) ||
            !string.Equals(
                actor.Designation,
                binding.Designation,
                StringComparison.Ordinal) ||
            actor.AccessGrantId !=
                binding.AccessGrantId)
        {
            throw new ArtimationEvidenceTenantException(
                StatusCodes.Status403Forbidden,
                "artimation.evidence.actor_mismatch",
                "Current actor context does not match the immutable Artimation execution binding.");
        }
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ArtimationEvidenceTenantException(
                StatusCodes.Status409Conflict,
                "artimation.evidence.concurrency_conflict",
                "Artimation evidence materialization changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new ArtimationEvidenceTenantException(
                StatusCodes.Status409Conflict,
                "artimation.evidence.persistence_conflict",
                "Artimation evidence materialization violated a persistence constraint.",
                exception);
        }
    }

    private static ArtimationEvidenceTenantException
        BadRequest(
            string code,
            string message) =>
            new(
                StatusCodes.Status400BadRequest,
                code,
                message);

    private static ArtimationEvidenceTenantException
        NotFound(
            string code,
            string message) =>
            new(
                StatusCodes.Status404NotFound,
                code,
                message);

    private static ArtimationEvidenceTenantException
        Conflict(
            string code,
            string message) =>
            new(
                StatusCodes.Status409Conflict,
                code,
                message);
}
