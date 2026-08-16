using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidencePurgeTenantServiceTests
{
    [Fact]
    public async Task
        EligibleDirectEvidence_UsesExactTenantStorageAndPurges()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedDirectAsync(
                db,
                legalHold:
                    false);

        var storage =
            new FakeStorage();

        var service =
            new ArtifactEvidencePurgeTenantService(
                db,
                storage);

        var result =
            await service.PurgeAsync(
                Command(
                    setup));

        Assert.Equal(
            1,
            storage.DeleteInvocationCount);

        Assert.Equal(
            setup.OrganizationId,
            storage.LastDeleteRequest!
                .OrganizationId);

        Assert.Equal(
            setup.Version.StorageObjectKey,
            storage.LastDeleteRequest
                .StorageObjectKey);

        Assert.Equal(
            ArtifactStorageStates.Purged,
            result.StorageState);

        Assert.True(
            result.PhysicalObjectDeleteRequired);

        var persisted =
            await db.ArtifactVersions
                .SingleAsync(
                    x =>
                        x.Id ==
                            setup.Version.Id);

        /*
         * The finalized version itself stays immutable.
         * Effective physical state comes from the transition
         * ledger.
         */
        Assert.Equal(
            ArtifactStorageStates.Released,
            persisted.StorageState);

        var effectiveStorageState =
            await ArtifactEvidenceStorageStateResolver
                .ResolveAsync(
                    db,
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Version.Id,
                    persisted.StorageState);

        Assert.Equal(
            ArtifactStorageStates.Purged,
            effectiveStorageState);

        var downloadDecision =
            await new ArtifactEvidenceGovernanceTenantService(
                    db)
                .EvaluateDownloadAsync(
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Version.Id,
                    setup.NowUtc);

        Assert.False(
            downloadDecision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .StorageNotReleased,
            downloadDecision.Code);

        var audits =
            await db
                .Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .Where(
                    x =>
                        x.ArtifactVersionId ==
                            setup.Version.Id)
                .ToListAsync();

        Assert.Contains(
            audits,
            x =>
                x.EventType ==
                    ArtifactEvidenceGovernanceEventTypes
                        .PurgeRequested);

        var completed =
            Assert.Single(
                audits,
                x =>
                    x.EventType ==
                        ArtifactEvidenceGovernanceEventTypes
                            .Purged);

        Assert.DoesNotContain(
            setup.Version.StorageObjectKey,
            completed.DetailsJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        LegalHold_DeniesBeforeStorageInvocation()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedDirectAsync(
                db,
                legalHold:
                    true);

        var storage =
            new FakeStorage();

        var service =
            new ArtifactEvidencePurgeTenantService(
                db,
                storage);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidencePurgeDeniedException>(
                    () =>
                        service.PurgeAsync(
                            Command(
                                setup)));

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .LegalHold,
            exception.Code);

        Assert.Equal(
            0,
            storage.DeleteInvocationCount);
    }

    [Fact]
    public async Task
        ProviderFailure_LeavesPurgePending_AndRetryCompletes()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedDirectAsync(
                db,
                legalHold:
                    false);

        var storage =
            new FakeStorage
            {
                FailuresRemaining =
                    1
            };

        var service =
            new ArtifactEvidencePurgeTenantService(
                db,
                storage);

        await Assert.ThrowsAsync<
            ArtifactEvidencePurgeExecutionException>(
                () =>
                    service.PurgeAsync(
                        Command(
                            setup)));

        var pending =
            await db.ArtifactVersions
                .SingleAsync(
                    x =>
                        x.Id ==
                            setup.Version.Id);

        Assert.Equal(
            ArtifactStorageStates.Released,
            pending.StorageState);

        var effectivePendingState =
            await ArtifactEvidenceStorageStateResolver
                .ResolveAsync(
                    db,
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Version.Id,
                    pending.StorageState);

        Assert.Equal(
            ArtifactStorageStates.PurgePending,
            effectivePendingState);

        var result =
            await service.PurgeAsync(
                Command(
                    setup));

        Assert.Equal(
            2,
            storage.DeleteInvocationCount);

        Assert.Equal(
            ArtifactStorageStates.Purged,
            result.StorageState);

        var requested =
            await db
                .Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .CountAsync(
                    x =>
                        x.ArtifactVersionId ==
                            setup.Version.Id &&
                        x.EventType ==
                            ArtifactEvidenceGovernanceEventTypes
                                .PurgeRequested);

        Assert.Equal(
            1,
            requested);
    }

    [Fact]
    public async Task
        ReusedTarget_PurgesLogically_WithoutDeletingSharedSource()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedReuseAsync(
                db);

        var storage =
            new FakeStorage();

        var service =
            new ArtifactEvidencePurgeTenantService(
                db,
                storage);

        var result =
            await service.PurgeAsync(
                new PurgeArtifactEvidenceCommand(
                    setup.OrganizationId,
                    setup.TargetAssessment.Id,
                    setup.TargetArtifact.Id,
                    setup.TargetVersion.Id,
                    setup.NowUtc,
                    Actor(
                        setup.OrganizationId)));

        Assert.Equal(
            0,
            storage.DeleteInvocationCount);

        Assert.False(
            result.PhysicalObjectDeleteRequired);

        Assert.Equal(
            ArtifactStorageStates.Purged,
            result.StorageState);

        Assert.Single(
            await db
                .Set<
                    ArtifactEvidenceReuseLineage>()
                .ToListAsync());

        var governance =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var sourceDecision =
            await governance.EvaluateRetentionAsync(
                setup.OrganizationId,
                setup.SourceAssessment.Id,
                setup.SourceArtifact.Id,
                setup.SourceVersion.Id,
                setup.NowUtc);

        Assert.True(
            sourceDecision.Allowed);
    }

    private static async Task<DirectSetup>
        SeedDirectAsync(
            TenantDbContext db,
            bool legalHold)
    {
        var nowUtc =
            new DateTime(
                2026,
                8,
                16,
                23,
                0,
                0,
                DateTimeKind.Utc);

        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Retention purge");

        var artifact =
            NewArtifact(
                assessment.Id,
                "Retained evidence");

        var version =
            NewVersion(
                artifact.Id,
                nowUtc,
                $"evidence/{Guid.NewGuid():N}");

        artifact.CurrentVersionId =
            version.Id;

        artifact.CurrentFinalizedVersionId =
            version.Id;

        db.AddRange(
            assessment,
            artifact,
            version);

        db.Set<
                ArtifactEvidenceRetentionPolicy>()
            .Add(
                new ArtifactEvidenceRetentionPolicy
                {
                    ArtifactVersionId =
                        version.Id,

                    AssessmentId =
                        assessment.Id,

                    ArtifactId =
                        artifact.Id,

                    RetainUntilUtc =
                        nowUtc.AddDays(-1),

                    LegalHold =
                        legalHold,

                    LegalHoldReason =
                        legalHold
                            ? "Litigation preservation"
                            : null,

                    LegalHoldByUserId =
                        legalHold
                            ? Guid.NewGuid()
                            : null,

                    LegalHoldAtUtc =
                        legalHold
                            ? nowUtc.AddDays(-5)
                            : null
                });

        await db.SaveChangesAsync();

        return new DirectSetup(
            organizationId,
            assessment,
            artifact,
            version,
            nowUtc);
    }

    private static async Task<ReuseSetup>
        SeedReuseAsync(
            TenantDbContext db)
    {
        var nowUtc =
            new DateTime(
                2026,
                8,
                16,
                23,
                30,
                0,
                DateTimeKind.Utc);

        var organizationId =
            Guid.NewGuid();

        var sourceAssessment =
            NewAssessment(
                "Prior assessment");

        var targetAssessment =
            NewAssessment(
                "Current assessment");

        var sourceArtifact =
            NewArtifact(
                sourceAssessment.Id,
                "Source evidence");

        var sourceVersion =
            NewVersion(
                sourceArtifact.Id,
                nowUtc,
                $"evidence/{Guid.NewGuid():N}");

        sourceArtifact.CurrentVersionId =
            sourceVersion.Id;

        sourceArtifact.CurrentFinalizedVersionId =
            sourceVersion.Id;

        var targetArtifact =
            NewArtifact(
                targetAssessment.Id,
                "Reused evidence");

        var targetVersion =
            NewVersion(
                targetArtifact.Id,
                nowUtc,
                sourceVersion.StorageObjectKey);

        targetVersion.FileName =
            sourceVersion.FileName;

        targetVersion.ContentType =
            sourceVersion.ContentType;

        targetVersion.FileSizeBytes =
            sourceVersion.FileSizeBytes;

        targetVersion.Sha256Hash =
            sourceVersion.Sha256Hash;

        targetArtifact.CurrentVersionId =
            targetVersion.Id;

        targetArtifact.CurrentFinalizedVersionId =
            targetVersion.Id;

        db.AddRange(
            sourceAssessment,
            targetAssessment,
            sourceArtifact,
            sourceVersion,
            targetArtifact,
            targetVersion);

        db.Set<
                ArtifactEvidenceReuseLineage>()
            .Add(
                new ArtifactEvidenceReuseLineage
                {
                    TargetOrganizationId =
                        organizationId,

                    SourceAssessmentId =
                        sourceAssessment.Id,

                    SourceArtifactId =
                        sourceArtifact.Id,

                    SourceArtifactVersionId =
                        sourceVersion.Id,

                    TargetAssessmentId =
                        targetAssessment.Id,

                    TargetAssessmentArtifactRequirementId =
                        Guid.NewGuid(),

                    TargetArtifactId =
                        targetArtifact.Id,

                    TargetArtifactVersionId =
                        targetVersion.Id,

                    SourceStorageObjectKeySnapshot =
                        sourceVersion.StorageObjectKey,

                    SourceSha256Snapshot =
                        sourceVersion.Sha256Hash,

                    SourceFileSizeBytesSnapshot =
                        sourceVersion.FileSizeBytes,

                    SourceFileNameSnapshot =
                        sourceVersion.FileName,

                    SourceContentTypeSnapshot =
                        sourceVersion.ContentType,

                    CreatedByUserId =
                        Guid.NewGuid(),

                    ActorOrganizationId =
                        organizationId,

                    AccessPath =
                        "DirectMember",

                    CreatedAtUtc =
                        nowUtc.AddDays(-10)
                });

        foreach (
            var item in new[]
            {
                (
                    sourceAssessment.Id,
                    sourceArtifact.Id,
                    sourceVersion.Id
                ),
                (
                    targetAssessment.Id,
                    targetArtifact.Id,
                    targetVersion.Id
                )
            }
        )
        {
            db.Set<
                    ArtifactEvidenceRetentionPolicy>()
                .Add(
                    new ArtifactEvidenceRetentionPolicy
                    {
                        AssessmentId =
                            item.Item1,

                        ArtifactId =
                            item.Item2,

                        ArtifactVersionId =
                            item.Item3,

                        RetainUntilUtc =
                            nowUtc.AddDays(-1),

                        LegalHold =
                            false
                    });
        }

        await db.SaveChangesAsync();

        return new ReuseSetup(
            organizationId,
            sourceAssessment,
            sourceArtifact,
            sourceVersion,
            targetAssessment,
            targetArtifact,
            targetVersion,
            nowUtc);
    }

    private static PurgeArtifactEvidenceCommand
        Command(
            DirectSetup setup)
    {
        return new PurgeArtifactEvidenceCommand(
            setup.OrganizationId,
            setup.Assessment.Id,
            setup.Artifact.Id,
            setup.Version.Id,
            setup.NowUtc,
            Actor(
                setup.OrganizationId));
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

    private static Assessment NewAssessment(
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

            RequireArtifactQaApproval =
                true
        };
    }

    private static Artifact NewArtifact(
        Guid assessmentId,
        string name)
    {
        return new Artifact
        {
            AssessmentId =
                assessmentId,

            Name =
                name,

            Status =
                ArtifactLifecycleStates.Finalized
        };
    }

    private static ArtifactVersion NewVersion(
        Guid artifactId,
        DateTime nowUtc,
        string storageObjectKey)
    {
        return new ArtifactVersion
        {
            ArtifactId =
                artifactId,

            VersionNumber =
                1,

            FileName =
                "retained-evidence.pdf",

            StorageObjectKey =
                storageObjectKey,

            ContentType =
                "application/pdf",

            FileSizeBytes =
                2048,

            Sha256Hash =
                new string(
                    'c',
                    64),

            LifecycleState =
                ArtifactVersionLifecycleStates.Finalized,

            StorageState =
                ArtifactStorageStates.Released,

            EvidenceObservedAtUtc =
                nowUtc.AddDays(-30),

            FreshUntilUtc =
                nowUtc.AddDays(30),

            ExpiresAtUtc =
                nowUtc.AddDays(30),

            FinalizedAtUtc =
                nowUtc.AddDays(-20),

            CreatedAtUtc =
                nowUtc.AddDays(-30)
        };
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

    private sealed record DirectSetup(
        Guid OrganizationId,
        Assessment Assessment,
        Artifact Artifact,
        ArtifactVersion Version,
        DateTime NowUtc);

    private sealed record ReuseSetup(
        Guid OrganizationId,
        Assessment SourceAssessment,
        Artifact SourceArtifact,
        ArtifactVersion SourceVersion,
        Assessment TargetAssessment,
        Artifact TargetArtifact,
        ArtifactVersion TargetVersion,
        DateTime NowUtc);

    private sealed class FakeStorage
        : IArtifactObjectStorage
    {
        public int DeleteInvocationCount
        {
            get;
            private set;
        }

        public int FailuresRemaining
        {
            get;
            set;
        }

        public ArtifactObjectStorageDeleteRequest?
            LastDeleteRequest
        {
            get;
            private set;
        }

        public Task<ArtifactObjectStorageDeleteResult>
            DeleteAsync(
                ArtifactObjectStorageDeleteRequest request,
                CancellationToken cancellationToken = default)
        {
            DeleteInvocationCount++;

            LastDeleteRequest =
                request;

            if (FailuresRemaining > 0)
            {
                FailuresRemaining--;

                throw new InvalidOperationException(
                    "Synthetic provider failure.");
            }

            return Task.FromResult(
                new ArtifactObjectStorageDeleteResult(
                    request.StorageObjectKey,
                    WasDeleted:
                        true));
        }

        public Task<ArtifactObjectStorageSession>
            BeginAsync(
                ArtifactObjectStorageSessionRequest request,
                CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<ArtifactObjectStoragePartDestination>
            AuthorizePartAsync(
                ArtifactObjectStoragePartRequest request,
                CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<ArtifactStoredObjectInfo>
            CompleteAsync(
                ArtifactObjectStorageCompletionRequest request,
                CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task AbortAsync(
            Guid organizationId,
            Guid uploadSessionId,
            string providerSessionId,
            string storageObjectKey,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}
