using Arty.Application.Artimation.Windows;
using System.Security.Cryptography;
using System.Text;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Tests.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class
    ArtimationEvidenceMaterializationTenantServiceTests
{
    private static readonly byte[] EvidenceBytes =
        Encoding.UTF8.GetBytes(
            "0123456789");

    [Fact]
    public async Task
        Prepare_creates_target_owned_materialization_and_upload()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            fixture.CreateService();

        var result =
            await service.PrepareAsync(
                fixture.PrepareCommand());

        Assert.Equal(
            ArtimationEvidenceMaterializationStates.Uploading,
            result.State);

        Assert.Equal(
            fixture.TargetOrganizationId,
            result.TargetOrganizationId);

        Assert.Equal(
            fixture.Assessment.Id,
            result.AssessmentId);

        Assert.Equal(
            fixture.Requirement.Id,
            result.AssessmentArtifactRequirementId);

        Assert.Equal(
            1,
            result.CollectionVersionNumber);

        Assert.Single(
            result.Outputs);

        Assert.Single(
            result.Mappings);

        var output =
            Assert.Single(
                result.Outputs);

        Assert.True(
            output.IsPrimary);

        Assert.NotEqual(
            Guid.Empty,
            output.ArtifactId);

        Assert.True(
            output.UploadSessionId.HasValue);

        Assert.False(
            output.ArtifactVersionId.HasValue);

        Assert.Equal(
            1,
            output.PartCount);

        Assert.Equal(
            0,
            output.CompletedPartCount);

        var requirement =
            await fixture.Db
                .AssessmentArtifactRequirements
                .SingleAsync(
                    x =>
                        x.Id ==
                            fixture.Requirement.Id);

        Assert.Null(
            requirement.ArtifactId);

        Assert.Equal(
            AssessmentArtifactRequirementStatuses.Pending,
            requirement.Status);
    }

    [Fact]
    public async Task
        Prepare_is_idempotent_for_same_job_and_manifest()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            fixture.CreateService();

        var first =
            await service.PrepareAsync(
                fixture.PrepareCommand());

        var second =
            await service.PrepareAsync(
                fixture.PrepareCommand());

        Assert.Equal(
            first.MaterializationId,
            second.MaterializationId);

        Assert.Equal(
            first.OutputManifestFingerprint,
            second.OutputManifestFingerprint);

        Assert.Equal(
            1,
            await fixture.Db
                .ArtimationEvidenceMaterializations
                .CountAsync());

        Assert.Equal(
            1,
            await fixture.Db
                .ArtimationEvidenceOutputs
                .CountAsync());

        Assert.Equal(
            1,
            await fixture.Db
                .ArtifactUploadSessions
                .CountAsync());
    }

    [Fact]
    public async Task
        Prepare_denies_actor_different_from_execution_binding()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            fixture.CreateService();

        var wrongActor =
            new DefinitionActorContext(
                Guid.NewGuid(),
                fixture.TargetOrganizationId,
                "DirectMember",
                null,
                null);

        var exception =
            await Assert.ThrowsAsync<
                ArtimationEvidenceTenantException>(
                    () =>
                        service.PrepareAsync(
                            fixture.PrepareCommand(
                                wrongActor)));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "artimation.evidence.actor_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Prepare_rejects_non_successful_job()
    {
        await using var fixture =
            await CreateFixtureAsync(
                jobState:
                    ArtimationJobStates.Failed);

        var service =
            fixture.CreateService();

        var exception =
            await Assert.ThrowsAsync<
                ArtimationEvidenceTenantException>(
                    () =>
                        service.PrepareAsync(
                            fixture.PrepareCommand()));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "artimation.evidence.job_not_succeeded",
            exception.Code);

        Assert.Empty(
            fixture.Db
                .ArtimationEvidenceMaterializations);
    }

    [Fact]
    public async Task
        Prepare_rejects_missing_resolved_assessment_mapping()
    {
        await using var fixture =
            await CreateFixtureAsync(
                includeResolvedMapping:
                    false);

        var service =
            fixture.CreateService();

        var exception =
            await Assert.ThrowsAsync<
                ArtimationEvidenceTenantException>(
                    () =>
                        service.PrepareAsync(
                            fixture.PrepareCommand()));

        Assert.Equal(
            "artimation.evidence.resolved_mapping_missing",
            exception.Code);

        Assert.Empty(
            fixture.Db
                .ArtimationEvidenceMaterializations);
    }

    [Fact]
    public async Task
        Completion_creates_quarantined_version_and_keeps_requirement_pending()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            fixture.CreateService();

        var prepared =
            await service.PrepareAsync(
                fixture.PrepareCommand());

        var output =
            Assert.Single(
                prepared.Outputs);

        var afterPart =
            await service.RecordPartAsync(
                new RecordArtimationEvidencePartCommand(
                    fixture.TargetOrganizationId,
                    prepared.MaterializationId,
                    output.OutputId,
                    1,
                    EvidenceBytes.LongLength,
                    fixture.Descriptor.Sha256Hex,
                    "etag-1",
                    fixture.Actor));

        Assert.Equal(
            1,
            afterPart.CompletedPartCount);

        Assert.True(
            afterPart.UploadConcurrencyToken.HasValue);

        var completed =
            await service.CompleteOutputAsync(
                new CompleteArtimationEvidenceOutputCommand(
                    fixture.TargetOrganizationId,
                    prepared.MaterializationId,
                    output.OutputId,
                    afterPart
                        .UploadConcurrencyToken!
                        .Value,
                    fixture.Actor));

        Assert.Equal(
            ArtimationEvidenceMaterializationStates.Quarantined,
            completed.State);

        Assert.Equal(
            1,
            completed.CompletedOutputCount);

        var completedOutput =
            Assert.Single(
                completed.Outputs);

        Assert.True(
            completedOutput.ArtifactVersionId.HasValue);

        var version =
            await fixture.Db.ArtifactVersions
                .SingleAsync(
                    x =>
                        x.Id ==
                            completedOutput
                                .ArtifactVersionId!
                                .Value);

        Assert.Equal(
            1,
            version.VersionNumber);

        Assert.Equal(
            ArtifactStorageStates.Quarantined,
            version.StorageState);

        Assert.Equal(
            fixture.Descriptor.Sha256Hex,
            version.Sha256Hash);

        Assert.Equal(
            fixture.Descriptor.ObservedAtUtc,
            version.EvidenceObservedAtUtc);

        var scan =
            await fixture.Db.ArtifactMalwareScans
                .SingleAsync(
                    x =>
                        x.ArtifactVersionId ==
                            version.Id);

        Assert.Equal(
            ArtifactMalwareScanStates.Pending,
            scan.Status);

        var requirement =
            await fixture.Db
                .AssessmentArtifactRequirements
                .SingleAsync(
                    x =>
                        x.Id ==
                            fixture.Requirement.Id);

        Assert.Equal(
            completedOutput.ArtifactId,
            requirement.ArtifactId);

        Assert.Equal(
            AssessmentArtifactRequirementStatuses.Pending,
            requirement.Status);

        Assert.Null(
            requirement.SatisfiedAtUtc);
    }

    [Fact]
    public async Task
        Refresh_reuses_artifact_and_creates_new_artifact_version()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            fixture.CreateService();

        var firstPrepared =
            await service.PrepareAsync(
                fixture.PrepareCommand());

        var firstCompleted =
            await CompleteSingleOutputAsync(
                fixture,
                service,
                firstPrepared,
                "etag-first");

        var firstOutput =
            Assert.Single(
                firstCompleted.Outputs);

        var secondExecution =
            await AddSuccessfulExecutionAsync(
                fixture);

        var secondPrepared =
            await service.PrepareAsync(
                new PrepareArtimationEvidenceCommand(
                    fixture.TargetOrganizationId,
                    secondExecution.Job.Id,
                    secondExecution.Attempt.Id,
                    new[]
                    {
                        fixture.Descriptor with
                        {
                            ObservedAtUtc =
                                fixture.Descriptor
                                    .ObservedAtUtc
                                    .AddMinutes(5)
                        }
                    },
                    fixture.Actor));

        var secondPreparedOutput =
            Assert.Single(
                secondPrepared.Outputs);

        Assert.Equal(
            2,
            secondPrepared.CollectionVersionNumber);

        Assert.Equal(
            firstOutput.ArtifactId,
            secondPreparedOutput.ArtifactId);

        var secondCompleted =
            await CompleteSingleOutputAsync(
                fixture,
                service,
                secondPrepared,
                "etag-second");

        var secondOutput =
            Assert.Single(
                secondCompleted.Outputs);

        Assert.Equal(
            firstOutput.ArtifactId,
            secondOutput.ArtifactId);

        Assert.NotEqual(
            firstOutput.ArtifactVersionId,
            secondOutput.ArtifactVersionId);

        var versions =
            await fixture.Db.ArtifactVersions
                .Where(
                    x =>
                        x.ArtifactId ==
                            firstOutput.ArtifactId)
                .OrderBy(
                    x => x.VersionNumber)
                .ToListAsync();

        Assert.Equal(
            2,
            versions.Count);

        Assert.Equal(
            new[]
            {
                1,
                2
            },
            versions
                .Select(x => x.VersionNumber)
                .ToArray());
    }

    [Fact]
    public async Task
        Get_by_job_does_not_cross_target_boundary()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            fixture.CreateService();

        _ =
            await service.PrepareAsync(
                fixture.PrepareCommand());

        var exception =
            await Assert.ThrowsAsync<
                ArtimationEvidenceTenantException>(
                    () =>
                        service.GetByJobAsync(
                            Guid.NewGuid(),
                            fixture.Job.Id));

        Assert.Equal(
            StatusCodes.Status404NotFound,
            exception.StatusCode);

        Assert.Equal(
            "artimation.evidence.not_found",
            exception.Code);
    }

    [Fact]
    public async Task Get_by_job_preserves_Organization_reads_but_rejects_foreign_active_Assessment()
    {
        await using var fixture = await CreateFixtureAsync();
        var service = fixture.CreateService();
        var prepared = await service.PrepareAsync(fixture.PrepareCommand());
        var scoped = await service.GetByJobAsync(prepared.TargetOrganizationId, fixture.Job.Id,
            assessmentScopeId: prepared.AssessmentId);
        Assert.Equal(prepared.MaterializationId, scoped.MaterializationId);
        Assert.Equal(scoped.MaterializationId, (await service.GetByJobAsync(prepared.TargetOrganizationId, fixture.Job.Id)).MaterializationId);
        var foreign = await Assert.ThrowsAsync<ArtimationEvidenceTenantException>(() =>
            service.GetByJobAsync(prepared.TargetOrganizationId, fixture.Job.Id, assessmentScopeId: Guid.NewGuid()));
        Assert.Equal(StatusCodes.Status404NotFound, foreign.StatusCode);
        Assert.Equal("artimation.evidence.not_found", foreign.Code);
    }
    private static async Task<
        ArtimationEvidenceMaterializationState>
        CompleteSingleOutputAsync(
            Fixture fixture,
            ArtimationEvidenceMaterializationTenantService
                service,
            ArtimationEvidenceMaterializationState
                prepared,
            string providerETag)
    {
        var output =
            Assert.Single(
                prepared.Outputs);

        var afterPart =
            await service.RecordPartAsync(
                new RecordArtimationEvidencePartCommand(
                    fixture.TargetOrganizationId,
                    prepared.MaterializationId,
                    output.OutputId,
                    1,
                    EvidenceBytes.LongLength,
                    output.ExpectedSha256,
                    providerETag,
                    fixture.Actor));

        return await service.CompleteOutputAsync(
            new CompleteArtimationEvidenceOutputCommand(
                fixture.TargetOrganizationId,
                prepared.MaterializationId,
                output.OutputId,
                afterPart
                    .UploadConcurrencyToken!
                    .Value,
                fixture.Actor));
    }

    private static async Task<Fixture>
        CreateFixtureAsync(
            string jobState =
                ArtimationJobStates.Succeeded,
            bool includeResolvedMapping =
                true,
            TenantDbContext? existingDb = null,
            DefinitionActorContext? existingActor = null,
            WindowsPowerShellTestExecutionRequest? scriptRequest = null, bool artifactOrigin = false, bool organizationOnly = false)
    {
        var db =
            existingDb ?? CreateDb();

        var targetOrganizationId =
            scriptRequest?.TargetOrganizationId ?? Guid.NewGuid();

        var userId =
            existingActor?.UserId ?? Guid.NewGuid();

        var actor =
            new DefinitionActorContext(
                userId,
                targetOrganizationId,
                "DirectMember",
                null,
                null);

        var frameworkId =
            Guid.NewGuid();

        var frameworkVersionId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Name =
                    "Artimation Evidence Assessment",

                FrameworkId =
                    frameworkId,

                FrameworkVersionId =
                    frameworkVersionId,

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "Rev. 2",

                AssessmentType =
                    "Internal",

                CreationMode =
                    "StartClean",

                Status =
                    "InProgress",

                VersionNumber =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var artimationDefinitionId =
            Guid.NewGuid();

        var artimationVersionId =
            Guid.NewGuid();

        var definition =
            new ArtifactDefinition
            {
                Key =
                    "identity.mfa_configuration",

                SourceType =
                    "Organization",

                SourceOrganizationId =
                    targetOrganizationId,

                Status =
                    "Published",

                CurrentPublishedVersionNumber =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var definitionVersion =
            new ArtifactDefinitionVersion
            {
                ArtifactDefinitionId =
                    definition.Id,

                VersionNumber =
                    1,

                Name =
                    "MFA Configuration",

                ArtifactType =
                    "Configuration",

                RequirementLevel =
                    "Required",

                CollectionMethod =
                    "Automated",

                ExpectedEvidenceMetadataJson =
                    "{}",

                ArtimationDefinitionId =
                    artimationDefinitionId,

                ArtimationVersionId =
                    artimationVersionId,

                Fingerprint =
                    new string('a', 64),

                PublishedAtUtc =
                    DateTime.UtcNow
                        .AddMinutes(-20)
            };

        var mapping =
            new ArtifactDefinitionFrameworkMapping
            {
                ArtifactDefinitionVersionId =
                    definitionVersion.Id,

                FrameworkId =
                    frameworkId,

                FrameworkVersionId =
                    frameworkVersionId,

                LogicalNodeId =
                    Guid.NewGuid(),

                MappingScope =
                    "Node"
            };

        definition.Versions.Add(
            definitionVersion);

        definitionVersion.FrameworkMappings.Add(
            mapping);

        var requirement =
            new AssessmentArtifactRequirement
            {
                AssessmentId =
                    assessment.Id,

                ArtifactDefinitionId =
                    definition.Id,

                ArtifactDefinitionVersionId =
                    definitionVersion.Id,

                DefinitionKey =
                    definition.Key,

                Name =
                    definitionVersion.Name,

                ArtifactType =
                    definitionVersion.ArtifactType,

                RequirementLevel =
                    definitionVersion.RequirementLevel,

                CollectionMethod =
                    definitionVersion.CollectionMethod,

                ExpectedEvidenceMetadataJson =
                    "{}",

                ArtimationDefinitionId =
                    artimationDefinitionId,

                ArtimationVersionId =
                    artimationVersionId,

                Status =
                    AssessmentArtifactRequirementStatuses.Pending,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var controlBinding =
            new AssessmentArtifactRequirementControlBinding
            {
                AssessmentId =
                    assessment.Id,

                AssessmentArtifactRequirementId =
                    requirement.Id,

                AssessmentFrameworkNodeId =
                    Guid.NewGuid(),

                ArtifactDefinitionVersionId =
                    definitionVersion.Id,

                FrameworkVersionIdSnapshot =
                    frameworkVersionId,

                LogicalNodeIdSnapshot =
                    mapping.LogicalNodeId!.Value,

                NodeKeySnapshot =
                    "IA.L2-3.5.3[a]",

                CodeSnapshot =
                    "IA.L2-3.5.3",

                TitleSnapshot =
                    "Use multifactor authentication",

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        var mappingFingerprint =
            ComputeMappingFingerprint(
                mapping);

        var binding =
            NewBinding(
                targetOrganizationId,
                userId,
                assessment,
                definitionVersion,
                artimationDefinitionId,
                artimationVersionId,
                mappingFingerprint);

        if (scriptRequest is not null)
        {
            binding.RunnerType = ArtimationRunnerTypes.Windows;
            binding.ConnectionId = scriptRequest.ConnectionId;
            binding.ConnectionVersionId = scriptRequest.ConnectionVersionId;
            binding.ConnectionFingerprint = scriptRequest.ConnectionFingerprint;
        }

        if (organizationOnly) binding.AssessmentId = null;
        if (artifactOrigin)
        {
            var artifact = new Artifact { OwnerOrganizationId = targetOrganizationId, Name = "Immutable origin", CollectionMethod = "Automatic" };
            definition.SourceType = "Customer"; definition.Key = "artifact." + artifact.Id.ToString("N") + ".automation";
            db.AddRange(artifact, new ArtifactArtimationOrigin { ArtifactDefinitionId = definition.Id, ArtifactId = artifact.Id,
                TargetOrganizationId = targetOrganizationId, ActorOrganizationId = targetOrganizationId, CreatedByUserId = userId });
        }
        var execution =
            NewExecution(
                binding,
                jobState);
        if (scriptRequest is not null)
            execution.Attempt.RunnerInstanceId = scriptRequest.RunnerInstanceId;

        db.Assessments.Add(
            assessment);

        db.ArtifactDefinitions.Add(
            definition);

        db.AssessmentArtifactRequirements.Add(
            requirement);

        if (includeResolvedMapping)
        {
            db.Set<
                    AssessmentArtifactRequirementControlBinding>()
                .Add(
                    controlBinding);
        }

        db.ArtimationExecutionBindings.Add(
            binding);

        db.ArtimationJobs.Add(
            execution.Job);

        await db.SaveChangesAsync();

        return new Fixture(
            db,
            new FakeStorage(),
            targetOrganizationId,
            actor,
            assessment,
            requirement,
            definitionVersion,
            mapping,
            execution.Job,
            execution.Attempt,
            Descriptor());
    }

    private static async Task<Execution>
        AddSuccessfulExecutionAsync(
            Fixture fixture)
    {
        var binding =
            NewBinding(
                fixture.TargetOrganizationId,
                fixture.Actor.UserId!.Value,
                fixture.Assessment,
                fixture.DefinitionVersion,
                fixture.Requirement
                    .ArtimationDefinitionId!
                    .Value,
                fixture.Requirement
                    .ArtimationVersionId!
                    .Value,
                ComputeMappingFingerprint(
                    fixture.Mapping));

        var execution =
            NewExecution(
                binding,
                ArtimationJobStates.Succeeded);

        fixture.Db.ArtimationExecutionBindings.Add(
            binding);

        fixture.Db.ArtimationJobs.Add(
            execution.Job);

        await fixture.Db.SaveChangesAsync();

        return execution;
    }

    private static ArtimationExecutionBinding
        NewBinding(
            Guid targetOrganizationId,
            Guid userId,
            Assessment assessment,
            ArtifactDefinitionVersion definitionVersion,
            Guid artimationDefinitionId,
            Guid artimationVersionId,
            string mappingFingerprint)
    {
        return new ArtimationExecutionBinding
        {
            ExecutionId =
                Guid.NewGuid(),

            CorrelationId =
                Guid.NewGuid(),

            RequestedByUserId =
                userId,

            ActorOrganizationId =
                targetOrganizationId,

            TargetOrganizationId =
                targetOrganizationId,

            AccessPath =
                "DirectMember",

            AssessmentId =
                assessment.Id,

            FrameworkId =
                assessment.FrameworkId,

            FrameworkVersionId =
                assessment.FrameworkVersionId,

            ArtifactDefinitionId =
                definitionVersion
                    .ArtifactDefinitionId,

            ArtifactDefinitionVersionId =
                definitionVersion.Id,

            ArtifactDefinitionFingerprint =
                definitionVersion.Fingerprint,

            ArtifactMappingFingerprint =
                mappingFingerprint,

            ArtimationDefinitionId =
                artimationDefinitionId,

            ArtimationVersionId =
                artimationVersionId,

            RecipeSourceType =
                "Organization",

            RecipeOwnerOrganizationId =
                targetOrganizationId,

            RecipeFingerprint =
                new string('b', 64),

            RunnerType =
                ArtimationRunnerTypes.Web,

            ServiceType =
                "microsoft.graph",

            ConnectionId =
                Guid.NewGuid(),

            ConnectionVersionId =
                Guid.NewGuid(),

            ConnectionFingerprint =
                new string('c', 64),

            CloudEnvironment =
                "Commercial",

            DestinationProfileFingerprint =
                new string('d', 64),

            BindingFingerprint =
                new string('e', 64),

            AuthorizedAtUtc =
                DateTime.UtcNow.AddMinutes(-10)
        };
    }

    private static Execution NewExecution(
        ArtimationExecutionBinding binding,
        string jobState)
    {
        var now =
            DateTime.UtcNow;

        var succeeded =
            string.Equals(
                jobState,
                ArtimationJobStates.Succeeded,
                StringComparison.Ordinal);

        var job =
            new ArtimationJob
            {
                ExecutionBindingId =
                    binding.Id,

                ExecutionId =
                    binding.ExecutionId,

                CorrelationId =
                    binding.CorrelationId,

                TargetOrganizationId =
                    binding.TargetOrganizationId,

                AssessmentId =
                    binding.AssessmentId,

                IdempotencyKey =
                    "evidence-" +
                    Guid.NewGuid()
                        .ToString("N"),

                BindingFingerprint =
                    binding.BindingFingerprint,

                RunnerType =
                    binding.RunnerType,

                CloudEnvironment =
                    binding.CloudEnvironment,

                State =
                    jobState,

                MaxAttempts =
                    1,

                AttemptCount =
                    1,

                RetryBaseDelaySeconds =
                    30,

                TimeoutSeconds =
                    120,

                CreatedAtUtc =
                    now.AddMinutes(-5),

                QueuedAtUtc =
                    now.AddMinutes(-5),

                StartedAtUtc =
                    now.AddMinutes(-4),

                CompletedAtUtc =
                    now.AddMinutes(-1),

                ConcurrencyToken =
                    Guid.NewGuid(),

                ExecutionBinding =
                    binding
            };

        var attempt =
            new ArtimationJobAttempt
            {
                JobId =
                    job.Id,

                AttemptNumber =
                    1,

                RunnerInstanceId =
                    Guid.NewGuid(),

                RunnerApplicationVersion =
                    "1.0.0",

                RunnerBuildSha256 =
                    new string('f', 64),

                State =
                    succeeded
                        ? ArtimationAttemptStates.Succeeded
                        : ArtimationAttemptStates.Failed,

                LeaseToken =
                    Guid.NewGuid(),

                LeaseAcquiredAtUtc =
                    now.AddMinutes(-4),

                LeaseExpiresAtUtc =
                    now.AddMinutes(1),

                LastHeartbeatAtUtc =
                    now.AddMinutes(-2),

                StartedAtUtc =
                    now.AddMinutes(-4),

                CompletedAtUtc =
                    now.AddMinutes(-1),

                Retryable =
                    false,

                ConcurrencyToken =
                    Guid.NewGuid(),

                Job =
                    job
            };

        job.Attempts.Add(
            attempt);

        return new Execution(
            job,
            attempt);
    }

    private static string ComputeMappingFingerprint(
        ArtifactDefinitionFrameworkMapping mapping)
    {
        return ArtimationFingerprint.ComputeObject(
            new[]
            {
                new
                {
                    mapping.Id,
                    mapping.FrameworkId,
                    mapping.FrameworkVersionId,
                    mapping.LogicalNodeId,
                    mapping.MappingScope
                }
            });
    }

    private static ArtimationEvidenceOutputDescriptor
        Descriptor()
    {
        return new ArtimationEvidenceOutputDescriptor(
            "primary",
            ArtimationEvidenceOutputKinds.Structured,
            "mfa-configuration.json",
            "application/json",
            EvidenceBytes.LongLength,
            Hash(EvidenceBytes),
            true,
            new DateTime(
                2026,
                8,
                19,
                20,
                0,
                0,
                DateTimeKind.Utc),
            """{"source":"Artimation"}""");
    }

    private static string Hash(
        byte[] value)
    {
        return Convert
            .ToHexString(
                SHA256.HashData(value))
            .ToLowerInvariant();
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "artimation-evidence-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed record Execution(
        ArtimationJob Job,
        ArtimationJobAttempt Attempt);

    private sealed class Fixture
        : IAsyncDisposable
    {
        public Fixture(
            TenantDbContext db,
            FakeStorage storage,
            Guid targetOrganizationId,
            DefinitionActorContext actor,
            Assessment assessment,
            AssessmentArtifactRequirement requirement,
            ArtifactDefinitionVersion definitionVersion,
            ArtifactDefinitionFrameworkMapping mapping,
            ArtimationJob job,
            ArtimationJobAttempt attempt,
            ArtimationEvidenceOutputDescriptor descriptor)
        {
            Db = db;
            Storage = storage;
            Uploads = new ArtifactUploadTestAdmission(targetOrganizationId, storage);
            TargetOrganizationId =
                targetOrganizationId;
            Actor = actor;
            Assessment = assessment;
            Requirement = requirement;
            DefinitionVersion =
                definitionVersion;
            Mapping = mapping;
            Job = job;
            Attempt = attempt;
            Descriptor = descriptor;
        }

        public TenantDbContext Db { get; }

        public FakeStorage Storage { get; }

        public ArtifactUploadTestAdmission Uploads { get; }

        public Guid TargetOrganizationId { get; }

        public DefinitionActorContext Actor { get; }

        public Assessment Assessment { get; }

        public AssessmentArtifactRequirement
            Requirement { get; }

        public ArtifactDefinitionVersion
            DefinitionVersion { get; }

        public ArtifactDefinitionFrameworkMapping
            Mapping { get; }

        public ArtimationJob Job { get; }

        public ArtimationJobAttempt Attempt { get; }

        public ArtimationEvidenceOutputDescriptor
            Descriptor { get; }

        public
            ArtimationEvidenceMaterializationTenantService
            CreateService()
        {
            return new
                ArtimationEvidenceMaterializationTenantService(
                    Db,
                    Storage,
                    uploads: Uploads);
        }

        public PrepareArtimationEvidenceCommand
            PrepareCommand(
                DefinitionActorContext? actor = null)
        {
            return new PrepareArtimationEvidenceCommand(
                TargetOrganizationId,
                Job.Id,
                Attempt.Id,
                new[]
                {
                    Descriptor
                },
                actor ??
                Actor);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
        }
    }

    private sealed class FakeStorage
        : IArtifactObjectStorage
    {
        private readonly Dictionary<
            Guid,
            ArtifactObjectStorageSessionRequest>
            _sessions =
                new();

        private readonly Dictionary<Guid, byte[]> _uploadedBytes = new();
        public bool FailComplete { get; set; }
        public int? FailOnBeginCall { get; set; }
        public int BeginCount { get; private set; }
        public int CompleteCount { get; private set; }

        public void UploadBytes(Guid uploadSessionId, Guid targetOrganizationId, byte[] bytes)
        {
            var session = _sessions[uploadSessionId];
            Assert.Equal(session.OrganizationId, targetOrganizationId);
            Assert.Equal(session.ExpectedBytes, bytes.LongLength);
            Assert.Equal(session.ExpectedSha256, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
            _uploadedBytes.Add(uploadSessionId, bytes.ToArray());
        }
        public Task<ArtifactObjectStorageSession>
            BeginAsync(
                ArtifactObjectStorageSessionRequest request,
                CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            BeginCount++;
            if (_sessions.TryGetValue(request.UploadSessionId, out var prior)) Assert.Equal(prior, request);
            _sessions[request.UploadSessionId] =
                request;
            if (FailOnBeginCall == BeginCount) throw new ArtifactObjectStorageUnavailableException("Synthetic Begin response lost after remote session creation.");

            return Task.FromResult(
                new ArtifactObjectStorageSession(
                    "provider-" +
                    request.UploadSessionId
                        .ToString("N")));
        }

        public Task<
            ArtifactObjectStoragePartDestination>
            AuthorizePartAsync(
                ArtifactObjectStoragePartRequest request,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ArtifactObjectStoragePartDestination(
                    $"https://storage.invalid/{request.UploadSessionId:N}/{request.PartNumber}",
                    DateTime.UtcNow.AddMinutes(10),
                    new Dictionary<string, string>()));
        }

        public Task<ArtifactStoredObjectInfo>
            CompleteAsync(
                ArtifactObjectStorageCompletionRequest request,
                CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CompleteCount++;
            if (FailComplete) throw new ArtifactObjectStorageUnavailableException("Synthetic completion response is unavailable.");

            if (
                !_sessions.TryGetValue(
                    request.UploadSessionId,
                    out var session))
            {
                throw new InvalidOperationException(
                    "Storage session was not initialized.");
            }

            Assert.Equal(session.OrganizationId, request.OrganizationId);
            Assert.Equal(session.StorageObjectKey, request.StorageObjectKey);
            if (_uploadedBytes.TryGetValue(request.UploadSessionId, out var bytes))
            {
                Assert.Equal(bytes.LongLength, request.Parts.Sum(x => x.Bytes));
                return Task.FromResult(new ArtifactStoredObjectInfo(
                    request.StorageObjectKey, bytes.LongLength,
                    Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()));
            }

            return Task.FromResult(
                new ArtifactStoredObjectInfo(
                    request.StorageObjectKey,
                    request.Parts.Sum(
                        x => x.Bytes),
                    session.ExpectedSha256));
        }

        public Task AbortAsync(
            Guid organizationId,
            Guid uploadSessionId,
            string providerSessionId,
            string storageObjectKey,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var session = Assert.Single(_sessions.Values.Where(value => value.OrganizationId == request.OrganizationId &&
                value.StorageObjectKey == request.StorageObjectKey));
            Assert.Equal(session.ExpectedBytes, request.ExpectedBytes);
            Assert.Equal(session.ExpectedSha256, request.ExpectedSha256);
            var deleted = _uploadedBytes.Remove(session.UploadSessionId);
            return Task.FromResult(new ArtifactObjectStorageDeleteResult(request.StorageObjectKey, deleted));
        }
    }
}