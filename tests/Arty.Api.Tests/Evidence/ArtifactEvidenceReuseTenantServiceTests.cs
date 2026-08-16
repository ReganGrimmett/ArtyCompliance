using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidenceReuseTenantServiceTests
{
    [Fact]
    public async Task
        Reuse_CreatesTargetScopedArtifactAndImmutableLineage()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(db);

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        var result =
            await service.ReuseAsync(
                Command(setup));

        Assert.True(
            result.WasCreated);

        var targetArtifact =
            await db.Artifacts
                .SingleAsync(
                    x =>
                        x.Id ==
                        result.TargetArtifactId);

        Assert.Equal(
            setup.TargetAssessment.Id,
            targetArtifact.AssessmentId);

        Assert.Equal(
            ArtifactLifecycleStates.Pending,
            targetArtifact.Status);

        var targetVersion =
            await db.ArtifactVersions
                .SingleAsync(
                    x =>
                        x.Id ==
                        result.TargetArtifactVersionId);

        Assert.Equal(
            ArtifactVersionLifecycleStates.Draft,
            targetVersion.LifecycleState);

        Assert.Equal(
            ArtifactStorageStates.Released,
            targetVersion.StorageState);

        Assert.Equal(
            setup.SourceVersion.Sha256Hash,
            targetVersion.Sha256Hash);

        Assert.Equal(
            setup.SourceVersion.StorageObjectKey,
            targetVersion.StorageObjectKey);

        var lineage =
            Assert.Single(
                db.Set<
                    ArtifactEvidenceReuseLineage>());

        Assert.Equal(
            setup.SourceVersion.Id,
            lineage.SourceArtifactVersionId);

        Assert.Equal(
            setup.SourceVersion.Sha256Hash,
            lineage.SourceSha256Snapshot);

        Assert.Equal(
            result.TargetArtifactVersionId,
            lineage.TargetArtifactVersionId);

        Assert.Equal(
            result.TargetArtifactId,
            setup.TargetRequirement.ArtifactId);
    }

    [Fact]
    public async Task
        Reuse_IsIdempotentForSameSourceAndTargetRequirement()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(db);

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        var first =
            await service.ReuseAsync(
                Command(setup));

        var second =
            await service.ReuseAsync(
                Command(setup));

        Assert.True(
            first.WasCreated);

        Assert.False(
            second.WasCreated);

        Assert.Equal(
            first.ReuseLineageId,
            second.ReuseLineageId);

        Assert.Single(
            db.Set<
                ArtifactEvidenceReuseLineage>());
    }

    [Fact]
    public async Task
        Reuse_RejectsSameAssessment()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(db);

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceReuseValidationException>(
                () =>
                    service.ReuseAsync(
                        new ReuseArtifactEvidenceCommand(
                            setup.OrganizationId,
                            setup.SourceAssessment.Id,
                            setup.SourceArtifact.Id,
                            setup.SourceVersion.Id,
                            setup.SourceAssessment.Id,
                            setup.TargetRequirement.Id,
                            Actor(
                                setup.OrganizationId))));

        Assert.Equal(
            "artifact.evidence.reuse_same_assessment",
            exception.Code);
    }

    [Fact]
    public async Task
        Reuse_RequiresExactArtifactDefinitionVersion()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                mismatchDefinitionVersion:
                    true);

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceReuseValidationException>(
                () =>
                    service.ReuseAsync(
                        Command(setup)));

        Assert.Equal(
            "artifact.evidence.reuse_definition_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Reuse_DoesNotOverwriteExistingCanonicalEvidence()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(db);

        setup.TargetRequirement.ArtifactId =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceReuseValidationException>(
                () =>
                    service.ReuseAsync(
                        Command(setup)));

        Assert.Equal(
            "artifact.evidence.reuse_target_has_evidence",
            exception.Code);
    }

    [Fact]
    public async Task
        Reuse_WrongTargetOrganizationFailsClosed()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(db);

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceReuseValidationException>(
                () =>
                    service.ReuseAsync(
                        new ReuseArtifactEvidenceCommand(
                            Guid.NewGuid(),
                            setup.SourceAssessment.Id,
                            setup.SourceArtifact.Id,
                            setup.SourceVersion.Id,
                            setup.TargetAssessment.Id,
                            setup.TargetRequirement.Id,
                            Actor(
                                setup.OrganizationId))));

        Assert.Contains(
            ArtifactEvidenceDecisionCodes
                .CrossTenantReuseDenied,
            exception.Code,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        ReusedVersion_UsesSourceMalwareVerificationForAccess()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                qaRequired:
                    false);

        var reuse =
            new ArtifactEvidenceReuseTenantService(
                db);

        var result =
            await reuse.ReuseAsync(
                Command(setup));

        var governance =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await governance.EvaluateDownloadAsync(
                setup.OrganizationId,
                setup.TargetAssessment.Id,
                result.TargetArtifactId,
                result.TargetArtifactVersionId,
                DateTime.UtcNow);

        Assert.True(
            decision.Allowed);
    }

    [Fact]
    public async Task
        SourceRetentionPurge_IsBlockedWhileReuseReferenceExists()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(db);

        db.Set<
                ArtifactEvidenceRetentionPolicy>()
            .Add(
                new ArtifactEvidenceRetentionPolicy
                {
                    AssessmentId =
                        setup.SourceAssessment.Id,

                    ArtifactId =
                        setup.SourceArtifact.Id,

                    ArtifactVersionId =
                        setup.SourceVersion.Id,

                    RetainUntilUtc =
                        DateTime.UtcNow
                            .AddDays(-1),

                    LegalHold =
                        false
                });

        await db.SaveChangesAsync();

        var reuse =
            new ArtifactEvidenceReuseTenantService(
                db);

        await reuse.ReuseAsync(
            Command(setup));

        var governance =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await governance.EvaluateRetentionAsync(
                setup.OrganizationId,
                setup.SourceAssessment.Id,
                setup.SourceArtifact.Id,
                setup.SourceVersion.Id,
                DateTime.UtcNow);

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .ActiveReuseReference,
            decision.Code);
    }

    private static ReuseArtifactEvidenceCommand
        Command(
            EvidenceSetup setup)
    {
        return new(
            setup.OrganizationId,
            setup.SourceAssessment.Id,
            setup.SourceArtifact.Id,
            setup.SourceVersion.Id,
            setup.TargetAssessment.Id,
            setup.TargetRequirement.Id,
            Actor(
                setup.OrganizationId));
    }

    private static async Task<EvidenceSetup>
        SeedAsync(
            TenantDbContext db,
            bool qaRequired = true,
            bool mismatchDefinitionVersion = false)
    {
        var organizationId =
            Guid.NewGuid();

        var definitionId =
            Guid.NewGuid();

        var definitionVersionId =
            Guid.NewGuid();

        var sourceAssessment =
            Assessment(
                "Source Assessment");

        var targetAssessment =
            Assessment(
                "Target Assessment");

        var sourceArtifact =
            new Artifact
            {
                AssessmentId =
                    sourceAssessment.Id,

                Name =
                    "Finalized Source Evidence",

                Status =
                    ArtifactLifecycleStates.Finalized,

                IsDeleted =
                    false
            };

        var sourceVersion =
            new ArtifactVersion
            {
                ArtifactId =
                    sourceArtifact.Id,

                VersionNumber =
                    1,

                FileName =
                    "evidence.pdf",

                StorageObjectKey =
                    $"released/{Guid.NewGuid():N}",

                ContentType =
                    "application/pdf",

                FileSizeBytes =
                    4096,

                Sha256Hash =
                    new string(
                        'a',
                        64),

                LifecycleState =
                    ArtifactVersionLifecycleStates
                        .Finalized,

                StorageState =
                    ArtifactStorageStates.Released,

                EvidenceObservedAtUtc =
                    DateTime.UtcNow
                        .AddDays(-10),

                FreshUntilUtc =
                    DateTime.UtcNow
                        .AddDays(20),

                ExpiresAtUtc =
                    DateTime.UtcNow
                        .AddDays(30),

                FinalizedAtUtc =
                    DateTime.UtcNow
                        .AddDays(-1),

                FinalizedByUserId =
                    Guid.NewGuid()
            };

        sourceArtifact.CurrentVersionId =
            sourceVersion.Id;

        sourceArtifact.CurrentFinalizedVersionId =
            sourceVersion.Id;

        var sourceRequirement =
            Requirement(
                sourceAssessment.Id,
                definitionId,
                definitionVersionId,
                "Source Requirement");

        sourceRequirement.ArtifactId =
            sourceArtifact.Id;

        sourceRequirement.Status =
            "Satisfied";

        sourceRequirement.SatisfiedAtUtc =
            DateTime.UtcNow
                .AddDays(-1);

        var targetRequirement =
            Requirement(
                targetAssessment.Id,
                definitionId,
                mismatchDefinitionVersion
                    ? Guid.NewGuid()
                    : definitionVersionId,
                "Target Requirement");

        db.AddRange(
            sourceAssessment,
            targetAssessment,
            sourceArtifact,
            sourceVersion,
            sourceRequirement,
            targetRequirement);

        db.Set<
                ArtifactEvidenceGovernanceSettings>()
            .Add(
                new ArtifactEvidenceGovernanceSettings
                {
                    RequireArtifactQaApproval =
                        qaRequired,

                    DefaultRetentionDays =
                        365
                });

        await db.SaveChangesAsync();

        var now =
            DateTime.UtcNow;

        db.ArtifactMalwareScans.Add(
            new ArtifactMalwareScan
            {
                OrganizationId =
                    organizationId,

                AssessmentId =
                    sourceAssessment.Id,

                ArtifactId =
                    sourceArtifact.Id,

                ArtifactVersionId =
                    sourceVersion.Id,

                AttemptNumber =
                    1,

                ProviderScanId =
                    $"scan-{Guid.NewGuid():N}",

                Status =
                    ArtifactMalwareScanStates.Clean,

                EngineName =
                    "TestScanner",

                EngineVersion =
                    "1.0",

                SignatureVersion =
                    "2026.08.16",

                VerifiedStorageObjectKey =
                    sourceVersion.StorageObjectKey,

                VerifiedBytes =
                    sourceVersion.FileSizeBytes,

                VerifiedSha256 =
                    sourceVersion.Sha256Hash,

                StartedAtUtc =
                    now.AddSeconds(-5),

                LastCheckedAtUtc =
                    now,

                CompletedAtUtc =
                    now,

                RequestedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    organizationId,

                AccessPath =
                    "DirectMember",

                ConcurrencyToken =
                    Guid.NewGuid()
            });

        await db.SaveChangesAsync();

        return new(
            organizationId,
            sourceAssessment,
            targetAssessment,
            sourceArtifact,
            sourceVersion,
            sourceRequirement,
            targetRequirement);
    }

    private static Assessment Assessment(
        string name)
    {
        return new Assessment
        {
            Name =
                name,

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

            IsFinalized =
                false
        };
    }

    private static AssessmentArtifactRequirement
        Requirement(
            Guid assessmentId,
            Guid definitionId,
            Guid definitionVersionId,
            string name)
    {
        return new AssessmentArtifactRequirement
        {
            AssessmentId =
                assessmentId,

            ArtifactDefinitionId =
                definitionId,

            ArtifactDefinitionVersionId =
                definitionVersionId,

            DefinitionKey =
                $"evidence.{Guid.NewGuid():N}",

            Name =
                name,

            ArtifactType =
                "Evidence",

            RequirementLevel =
                "Required",

            CollectionMethod =
                "Manual",

            ExpectedEvidenceMetadataJson =
                "{}",

            Status =
                "Pending"
        };
    }

    private static DefinitionActorContext Actor(
        Guid organizationId)
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            organizationId,
            "DirectMember",
            null,
            null);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed record EvidenceSetup(
        Guid OrganizationId,
        Assessment SourceAssessment,
        Assessment TargetAssessment,
        Artifact SourceArtifact,
        ArtifactVersion SourceVersion,
        AssessmentArtifactRequirement
            SourceRequirement,
        AssessmentArtifactRequirement
            TargetRequirement);
}