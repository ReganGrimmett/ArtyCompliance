using Arty.Api.Data.Tenant;
using Arty.Api.Tests.Artifacts;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactQuarantineTenantServiceTests
{
    [Fact]
    public async Task StartScan_TransitionsPendingToRunning()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        var result =
            await service.StartAsync(
                Command(setup));

        Assert.Equal(
            ArtifactMalwareScanStates.Running,
            result.ScanStatus);
    }

    [Fact]
    public async Task CleanResult_ReleasesVersion()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);

        db.Set<
                ArtifactEvidenceGovernanceSettings>()
            .Add(
                new ArtifactEvidenceGovernanceSettings
                {
                    RequireArtifactQaApproval =
                        true,

                    DefaultRetentionDays =
                        30
                });

        await db.SaveChangesAsync();
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(
            Command(setup));

        scanner.ResultStatus =
            ArtifactMalwareScanStates.Clean;

        var result =
            await service.RefreshAsync(
                Refresh(setup));

        Assert.Equal(
            ArtifactStorageStates.Released,
            result.StorageState);

        Assert.Single(
            db.ArtifactStorageStateTransitions);
        /*
         * A terminal refresh must not create a second
         * retention snapshot or recalculate the first.
         */
        var second =
            await service.RefreshAsync(
                Refresh(setup));

        Assert.Equal(
            ArtifactStorageStates.Released,
            second.StorageState);

        var retention =
            Assert.Single(
                db.Set<
                    ArtifactEvidenceRetentionPolicy>());

        Assert.Equal(
            setup.Assessment.Id,
            retention.AssessmentId);

        Assert.Equal(
            setup.Artifact.Id,
            retention.ArtifactId);

        Assert.Equal(
            setup.Version.Id,
            retention.ArtifactVersionId);

        Assert.True(
            retention.RetainUntilUtc.HasValue);

        Assert.InRange(
            retention.RetainUntilUtc!.Value,
            DateTime.UtcNow.AddDays(29),
            DateTime.UtcNow.AddDays(31));

        Assert.Single(
            db.Set<
                ArtifactEvidenceRetentionPolicy>());
    }

    [Fact]
    public async Task MaliciousResult_RejectsVersion()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(
            Command(setup));

        scanner.ResultStatus =
            ArtifactMalwareScanStates.Malicious;

        scanner.DetectionName =
            "Test.Malware";

        var result =
            await service.RefreshAsync(
                Refresh(setup));

        Assert.Equal(
            ArtifactStorageStates.Rejected,
            result.StorageState);

        Assert.Equal(
            ArtifactLifecycleStates.Rejected,
            setup.Artifact.Status);
    }

    [Fact]
    public async Task ScannerIdentityMismatch_LeavesEvidenceQuarantined()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(
            Command(setup));

        scanner.ResultStatus =
            ArtifactMalwareScanStates.Clean;

        scanner.OverrideSha256 =
            new string('b', 64);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactQuarantineValidationException>(
                    () =>
                        service.RefreshAsync(
                            Refresh(setup)));

        Assert.Equal(
            "artifact.quarantine.provider_identity_mismatch",
            exception.Code);

        Assert.Equal(
            ArtifactStorageStates.Quarantined,
            setup.Version.StorageState);
    }

    [Fact]
    public async Task ScannerError_RemainsQuarantined()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(
            Command(setup));

        scanner.ResultStatus =
            ArtifactMalwareScanStates.Error;

        var result =
            await service.RefreshAsync(
                Refresh(setup));

        Assert.Equal(
            ArtifactStorageStates.Quarantined,
            result.StorageState);

        Assert.Equal(
            ArtifactMalwareScanStates.Error,
            result.ScanStatus);
    }

    [Fact]
    public async Task ErrorScan_CanRetryWithNewAttempt()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(
            Command(setup));

        scanner.ResultStatus =
            ArtifactMalwareScanStates.Error;

        await service.RefreshAsync(
            Refresh(setup));

        scanner.ResultStatus =
            ArtifactMalwareScanStates.Running;

        var retry =
            await service.StartAsync(
                Command(setup));

        Assert.Equal(
            2,
            retry.AttemptNumber);

        Assert.Equal(
            2,
            await db.ArtifactMalwareScans.CountAsync());
    }

    [Fact]
    public async Task AdministratorReleasedEvidence_IsScannedAndRejectedWhenMalwareIsDetected()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var actor = Actor();
        setup.Version.StorageState = ArtifactStorageStates.Released;
        db.ArtifactStorageStateTransitions.Add(new ArtifactStorageStateTransition
        {
            OrganizationId = setup.OrganizationId,
            AssessmentId = setup.Assessment.Id,
            ArtifactId = setup.Artifact.Id,
            ArtifactVersionId = setup.Version.Id,
            FromState = ArtifactStorageStates.Quarantined,
            ToState = ArtifactStorageStates.Released,
            ReasonCode = "artimation_admin_immediate_release",
            UserId = actor.UserId,
            ActorOrganizationId = actor.ActorOrganizationId,
            AccessPath = actor.AccessPath,
            OccurredAtUtc = DateTime.UtcNow
        });
        db.ArtifactFiles.Add(new ArtifactFile
        {
            ArtifactVersionId = setup.Version.Id,
            Ordinal = 1,
            FileName = setup.Version.FileName,
            StorageObjectKey = setup.Version.StorageObjectKey,
            ContentType = setup.Version.ContentType,
            FileSizeBytes = setup.Version.FileSizeBytes,
            Sha256Hash = setup.Version.Sha256Hash,
            StorageState = ArtifactStorageStates.Released
        });
        db.ArtifactMalwareScans.Add(new ArtifactMalwareScan
        {
            OrganizationId = setup.OrganizationId,
            AssessmentId = setup.Assessment.Id,
            ArtifactId = setup.Artifact.Id,
            ArtifactVersionId = setup.Version.Id,
            AttemptNumber = 1,
            Status = ArtifactMalwareScanStates.Pending,
            ReleaseGateRequired = false,
            RequestedByUserId = actor.UserId,
            ActorOrganizationId = actor.ActorOrganizationId,
            AccessPath = actor.AccessPath,
            ConcurrencyToken = Guid.NewGuid()
        });
        await db.SaveChangesAsync();
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(Command(setup));
        scanner.ResultStatus = ArtifactMalwareScanStates.Malicious;
        scanner.DetectionName = "Test.Malware";
        var result = await service.RefreshAsync(Refresh(setup));

        Assert.Equal(ArtifactStorageStates.Rejected, result.StorageState);
        Assert.Equal(ArtifactLifecycleStates.Rejected, setup.Artifact.Status);
        Assert.Equal(ArtifactStorageStates.Rejected, (await db.ArtifactFiles.SingleAsync()).StorageState);
        Assert.Contains(db.ArtifactStorageStateTransitions,
            transition => transition.FromState == ArtifactStorageStates.Released &&
                transition.ToState == ArtifactStorageStates.Rejected &&
                transition.ReasonCode == "malware_detected");
    }

    [Fact]
    public async Task CrossTenantScanAccess_FailsClosed()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(
            Command(setup));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactQuarantineValidationException>(
                    () =>
                        service.GetAsync(
                            Guid.NewGuid(),
                            setup.Assessment.Id,
                            setup.Artifact.Id,
                            setup.Version.Id));

        Assert.Equal(
            "artifact.quarantine.scan_not_found",
            exception.Code);
    }

    [Fact]
    public async Task ReleasedVersion_CannotStartAnotherScan()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);

        setup.Version.StorageState =
            ArtifactStorageStates.Released;

        db.ArtifactStorageStateTransitions.Add(
            new ArtifactStorageStateTransition
            {
                OrganizationId =
                    setup.OrganizationId,

                AssessmentId =
                    setup.Assessment.Id,

                ArtifactId =
                    setup.Artifact.Id,

                ArtifactVersionId =
                    setup.Version.Id,

                FromState =
                    ArtifactStorageStates.Quarantined,

                ToState =
                    ArtifactStorageStates.Released,

                ReasonCode =
                    "test"
            });

        await db.SaveChangesAsync();

        var service =
            new ArtifactQuarantineTenantService(
                db,
                new FakeScanner());

        await Assert.ThrowsAsync<
            ArtifactQuarantineValidationException>(
                () =>
                    service.StartAsync(
                        Command(setup)));
    }

    [Fact]
    public async Task TerminalRefresh_IsIdempotent()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var scanner = new FakeScanner();
        var service = new ArtifactQuarantineTenantService(db, scanner);

        await service.StartAsync(
            Command(setup));

        scanner.ResultStatus =
            ArtifactMalwareScanStates.Clean;

        var first =
            await service.RefreshAsync(
                Refresh(setup));

        var second =
            await service.RefreshAsync(
                Refresh(setup));

        Assert.Equal(
            first.MalwareScanId,
            second.MalwareScanId);

        Assert.Single(
            db.ArtifactStorageStateTransitions);
    }

    [Fact]
    public async Task NewUploadCompletion_CreatesPendingScan()
    {
        await using var db = CreateDb();

        var assessment =
            Assessment();

        var artifact =
            new Artifact
            {
                AssessmentId = assessment.Id,
                Name = "Upload Evidence",
                Status = ArtifactLifecycleStates.Pending
            };

        db.AddRange(
            assessment,
            artifact);

        await db.SaveChangesAsync();

        var organizationId =
            Guid.NewGuid();

        var storage =
            new UploadStorage();

        var upload =
            ArtifactUploadTestAdmission.CreateService(db, organizationId, storage,
                ArtifactUploadLimits.Default with
                { PartSizeBytes = 10, TenantQuotaBytes = 1000, MaxBatchBytes = 1000 });

        var started =
            await upload.StartAsync(
                new StartArtifactUploadCommand(
                    organizationId,
                    assessment.Id,
                    artifact.Id,
                    Guid.NewGuid(),
                    null,
                    "evidence.pdf",
                    "application/pdf",
                    10,
                    new string('a', 64),
                    Actor()));

        var withPart =
            await upload.RecordPartAsync(
                new RecordArtifactUploadPartCommand(
                    organizationId,
                    assessment.Id,
                    artifact.Id,
                    started.UploadSessionId,
                    1,
                    10,
                    new string('a', 64),
                    "etag",
                    Actor()));

        await upload.CompleteAsync(
            new CompleteArtifactUploadCommand(
                organizationId,
                assessment.Id,
                artifact.Id,
                started.UploadSessionId,
                withPart.ConcurrencyToken,
                Actor()));

        var scan =
            await db.ArtifactMalwareScans
                .SingleAsync();

        Assert.Equal(
            ArtifactMalwareScanStates.Pending,
            scan.Status);
    }

    [Fact]
    public async Task BoundedProgressSweep_StartsPendingThenRefreshesAndReleasesCleanEvidence()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var actor = Actor();
        db.ArtifactMalwareScans.Add(new ArtifactMalwareScan
        {
            OrganizationId = setup.OrganizationId,
            AssessmentId = setup.Assessment.Id,
            ArtifactId = setup.Artifact.Id,
            ArtifactVersionId = setup.Version.Id,
            AttemptNumber = 1,
            Status = ArtifactMalwareScanStates.Pending,
            RequestedByUserId = actor.UserId,
            ActorOrganizationId = actor.ActorOrganizationId,
            AccessPath = actor.AccessPath,
            Designation = actor.Designation,
            AccessGrantId = actor.AccessGrantId
        });
        await db.SaveChangesAsync();
        var scanner = new FakeScanner();
        var progress = new ArtifactMalwareScanProgressTenantService(db, scanner);

        var started = await progress.SweepAsync(setup.OrganizationId, 10);
        Assert.Equal(1, started.Started);
        Assert.Equal(0, started.Unavailable);
        Assert.Equal(ArtifactMalwareScanStates.Running,
            (await db.ArtifactMalwareScans.SingleAsync()).Status);

        scanner.ResultStatus = ArtifactMalwareScanStates.Clean;
        var refreshed = await progress.SweepAsync(setup.OrganizationId, 10);
        Assert.Equal(1, refreshed.Refreshed);
        Assert.Equal(1, refreshed.Completed);
        Assert.Equal(0, refreshed.Unavailable);
        Assert.Equal(ArtifactStorageStates.Released,
            (await db.ArtifactVersions.SingleAsync()).StorageState);
    }

    [Fact]
    public async Task BoundedProgressSweep_FailsClosedWhenScannerIsUnavailable()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var actor = Actor();
        db.ArtifactMalwareScans.Add(new ArtifactMalwareScan
        {
            OrganizationId = setup.OrganizationId,
            AssessmentId = setup.Assessment.Id,
            ArtifactId = setup.Artifact.Id,
            ArtifactVersionId = setup.Version.Id,
            AttemptNumber = 1,
            Status = ArtifactMalwareScanStates.Pending,
            RequestedByUserId = actor.UserId,
            ActorOrganizationId = actor.ActorOrganizationId,
            AccessPath = actor.AccessPath
        });
        await db.SaveChangesAsync();

        var result = await new ArtifactMalwareScanProgressTenantService(
            db, new DisabledArtifactMalwareScanner()).SweepAsync(setup.OrganizationId, 10);

        Assert.Equal(1, result.Unavailable);
        Assert.Equal(ArtifactMalwareScanStates.Pending,
            (await db.ArtifactMalwareScans.SingleAsync()).Status);
        Assert.Equal(ArtifactStorageStates.Quarantined,
            (await db.ArtifactVersions.SingleAsync()).StorageState);
    }
    [Fact]
    public async Task BoundedProgressSweep_ProcessesOnlyLatestAttemptPerEvidenceVersion()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db);
        var actor = Actor();
        db.ArtifactMalwareScans.AddRange(
            new ArtifactMalwareScan
            {
                OrganizationId = setup.OrganizationId,
                AssessmentId = setup.Assessment.Id,
                ArtifactId = setup.Artifact.Id,
                ArtifactVersionId = setup.Version.Id,
                AttemptNumber = 1,
                Status = ArtifactMalwareScanStates.Error,
                RequestedByUserId = actor.UserId,
                ActorOrganizationId = actor.ActorOrganizationId,
                AccessPath = actor.AccessPath,
                RequestedAtUtc = DateTime.UtcNow.AddMinutes(-2),
                ConcurrencyToken = Guid.NewGuid()
            },
            new ArtifactMalwareScan
            {
                OrganizationId = setup.OrganizationId,
                AssessmentId = setup.Assessment.Id,
                ArtifactId = setup.Artifact.Id,
                ArtifactVersionId = setup.Version.Id,
                AttemptNumber = 2,
                Status = ArtifactMalwareScanStates.Running,
                ProviderScanId = "current-scan",
                RequestedByUserId = actor.UserId,
                ActorOrganizationId = actor.ActorOrganizationId,
                AccessPath = actor.AccessPath,
                RequestedAtUtc = DateTime.UtcNow.AddMinutes(-1),
                StartedAtUtc = DateTime.UtcNow.AddMinutes(-1),
                ConcurrencyToken = Guid.NewGuid()
            });
        await db.SaveChangesAsync();
        var scanner = new FakeScanner();

        var result = await new ArtifactMalwareScanProgressTenantService(db, scanner)
            .SweepAsync(setup.OrganizationId, 10);

        Assert.Equal(0, result.Started);
        Assert.Equal(1, result.Refreshed);
        Assert.Equal(0, result.Unavailable);
        Assert.Equal(0, scanner.StartCalls);
        Assert.Equal(1, scanner.ResultCalls);
        Assert.Equal(2, await db.ArtifactMalwareScans.CountAsync());
    }
    private static async Task<Setup> SeedAsync(
        TenantDbContext db)
    {
        var assessment = Assessment();

        var artifact =
            new Artifact
            {
                AssessmentId = assessment.Id,
                Name = "Evidence",
                Status = ArtifactLifecycleStates.Pending
            };

        var version =
            new ArtifactVersion
            {
                ArtifactId = artifact.Id,
                VersionNumber = 1,
                LifecycleState =
                    ArtifactVersionLifecycleStates.Draft,
                StorageState =
                    ArtifactStorageStates.Quarantined,
                FileName = "evidence.pdf",
                StorageObjectKey =
                    $"quarantine/{Guid.NewGuid():N}",
                ContentType = "application/pdf",
                FileSizeBytes = 10,
                Sha256Hash = new string('a', 64)
            };

        artifact.CurrentVersionId =
            version.Id;

        db.AddRange(
            assessment,
            artifact,
            version);

        await db.SaveChangesAsync();

        return new Setup(
            Guid.NewGuid(),
            assessment,
            artifact,
            version);
    }

    private static Assessment Assessment()
    {
        return new Assessment
        {
            Name = "Quarantine Test",
            Framework = "CMMC",
            Level = "2",
            Revision = "2",
            AssessmentType = "Self",
            Status = "In Progress",
            WorkflowState = "InProgress"
        };
    }

    private static StartArtifactMalwareScanCommand
        Command(
            Setup setup)
    {
        return new StartArtifactMalwareScanCommand(
            setup.OrganizationId,
            setup.Assessment.Id,
            setup.Artifact.Id,
            setup.Version.Id,
            Actor());
    }

    private static RefreshArtifactMalwareScanCommand
        Refresh(
            Setup setup)
    {
        return new RefreshArtifactMalwareScanCommand(
            setup.OrganizationId,
            setup.Assessment.Id,
            setup.Artifact.Id,
            setup.Version.Id,
            Actor());
    }

    private static DefinitionActorContext Actor()
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "DirectMember",
            null,
            null);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }

    private sealed record Setup(
        Guid OrganizationId,
        Assessment Assessment,
        Artifact Artifact,
        ArtifactVersion Version);

    private sealed class FakeScanner
        : IArtifactMalwareScanner
    {
        public int StartCalls { get; private set; }

        public int ResultCalls { get; private set; }

        public string ResultStatus { get; set; } =
            ArtifactMalwareScanStates.Running;

        public string? DetectionName { get; set; }

        public string? OverrideSha256 { get; set; }

        public Task<ArtifactMalwareScanJob> StartAsync(
            ArtifactMalwareScanRequest request,
            CancellationToken cancellationToken = default)
        {
            StartCalls++;
            return Task.FromResult(
                new ArtifactMalwareScanJob(
                    $"scan-{request.ScanId:N}"));
        }

        public Task<ArtifactMalwareScanProviderResult>
            GetResultAsync(
                ArtifactMalwareScanRequest request,
                string providerScanId,
                CancellationToken cancellationToken = default)
        {
            ResultCalls++;
            return Task.FromResult(
                new ArtifactMalwareScanProviderResult(
                    ResultStatus,
                    request.StorageObjectKey,
                    request.ExpectedBytes,
                    OverrideSha256 ??
                        request.ExpectedSha256,
                    "Test Scanner",
                    "1.0",
                    "2026.08",
                    DetectionName,
                    ResultStatus,
                    ResultStatus ==
                        ArtifactMalwareScanStates.Error
                        ? "scanner_error"
                        : null,
                    null,
                    DateTime.UtcNow));
        }
    }

    private sealed class UploadStorage
        : IArtifactObjectStorage
    {
        public Task<ArtifactObjectStorageSession>
            BeginAsync(
                ArtifactObjectStorageSessionRequest request,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ArtifactObjectStorageSession(
                    "upload"));
        }

        public Task<ArtifactObjectStoragePartDestination>
            AuthorizePartAsync(
                ArtifactObjectStoragePartRequest request,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ArtifactObjectStoragePartDestination(
                    "https://storage.invalid",
                    DateTime.UtcNow.AddMinutes(5),
                    new Dictionary<string, string>()));
        }

        public Task<ArtifactStoredObjectInfo>
            CompleteAsync(
                ArtifactObjectStorageCompletionRequest request,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ArtifactStoredObjectInfo(
                    request.StorageObjectKey,
                    request.Parts.Sum(x => x.Bytes),
                    new string('a', 64)));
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
    }
}
