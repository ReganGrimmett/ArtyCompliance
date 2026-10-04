using Arty.Api.Data.Tenant;
using Arty.Api.Tests.Artifacts;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactUploadTenantServiceTests
{
    [Fact]
    public async Task Start_CreatesOpaqueQuarantineKey()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage);

        var result =
            await service.StartAsync(
                StartCommand(setup));

        var session =
            await db.ArtifactUploadSessions
                .SingleAsync();

        Assert.Contains(
            "quarantine/",
            session.StorageObjectKey,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "evidence.pdf",
            session.StorageObjectKey,
            StringComparison.OrdinalIgnoreCase);

        Assert.Equal(
            ArtifactUploadSessionStates.Uploading,
            result.Status);
    }

    [Fact]
    public async Task
        Start_ReplayWithSameOperationId_ReturnsSameSession()
    {
        await using var db = CreateDb();

        var setup =
            await SetupAsync(db);

        var storage =
            new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var operationId =
            Guid.NewGuid();

        var command =
            StartCommand(
                setup,
                bytes:
                    10,
                operationId:
                    operationId);

        var first =
            await service.StartAsync(
                command);

        var second =
            await service.StartAsync(
                command);

        Assert.Equal(
            first.UploadSessionId,
            second.UploadSessionId);

        Assert.Equal(
            operationId,
            first.OperationId);

        Assert.Equal(
            operationId,
            second.OperationId);

        Assert.Single(
            db.ArtifactUploadSessions);

        Assert.Equal(
            1,
            storage.BeginCount);
    }

    [Fact]
    public async Task
        Start_ReusedOperationIdWithDifferentParameters_FailsClosed()
    {
        await using var db = CreateDb();

        var setup =
            await SetupAsync(db);

        var storage =
            new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var operationId =
            Guid.NewGuid();

        await service.StartAsync(
            StartCommand(
                setup,
                bytes:
                    10,
                operationId:
                    operationId));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactUploadValidationException>(
                    () =>
                        service.StartAsync(
                            StartCommand(
                                setup,
                                bytes:
                                    20,
                                operationId:
                                    operationId)));

        Assert.Equal(
            "artifact.upload.operation_reuse_conflict",
            exception.Code);

        Assert.Single(
            db.ArtifactUploadSessions);

        Assert.Equal(
            1,
            storage.BeginCount);
    }

    [Fact]
    public async Task
        Start_RejectsEmptyOperationId()
    {
        await using var db = CreateDb();

        var setup =
            await SetupAsync(db);

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, new FakeStorage(),
                Limits());

        var exception =
            await Assert.ThrowsAsync<
                ArtifactUploadValidationException>(
                    () =>
                        service.StartAsync(
                            StartCommand(
                                setup,
                                operationId:
                                    Guid.Empty)));

        Assert.Equal(
            "artifact.upload.operation_id_required",
            exception.Code);
    }

    [Fact]
    public async Task ActiveSessions_ReserveTenantQuota()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var limits =
            ArtifactUploadLimits.Default with
            {
                TenantQuotaBytes =
                    150
            };

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                limits);

        await service.StartAsync(
            StartCommand(
                setup,
                bytes:
                    100));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactUploadValidationException>(
                    () =>
                        service.StartAsync(
                            StartCommand(
                                setup,
                                bytes:
                                    100)));

        Assert.Equal(
            "artifact.upload.tenant_quota_exceeded",
            exception.Code);
    }

    [Fact]
    public async Task CrossTenantSessionAccess_FailsClosed()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage);

        var started =
            await service.StartAsync(
                StartCommand(setup));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactUploadValidationException>(
                    () =>
                        service.GetAsync(
                            Guid.NewGuid(),
                            setup.Assessment.Id,
                            setup.Artifact.Id,
                            started.UploadSessionId));

        Assert.Equal(
            "artifact.upload.session_not_found",
            exception.Code);
    }

    [Fact]
    public async Task CompletedPartReceipt_IsIdempotent()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var started =
            await service.StartAsync(
                StartCommand(
                    setup,
                    bytes:
                        10));

        var command =
            new RecordArtifactUploadPartCommand(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                started.UploadSessionId,
                1,
                10,
                new string('b', 64),
                "etag-1",
                Actor());

        await service.RecordPartAsync(command);
        await service.RecordPartAsync(command);

        Assert.Single(
            db.ArtifactUploadParts);
    }

    [Fact]
    public async Task Completion_RequiresAllParts()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var started =
            await service.StartAsync(
                StartCommand(
                    setup,
                    bytes:
                        20));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactUploadValidationException>(
                    () =>
                        service.CompleteAsync(
                            new CompleteArtifactUploadCommand(
                                setup.OrganizationId,
                                setup.Assessment.Id,
                                setup.Artifact.Id,
                                started.UploadSessionId,
                                started.ConcurrencyToken,
                                Actor())));

        Assert.Equal(
            "artifact.upload.parts_incomplete",
            exception.Code);
    }

    [Fact]
    public async Task Completion_VerifiesProviderHash()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);

        var storage =
            new FakeStorage
            {
                CompletionSha256 =
                    new string('f', 64)
            };

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var started =
            await CompleteSinglePartReceiptAsync(
                service,
                setup);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactUploadValidationException>(
                    () =>
                        service.CompleteAsync(
                            new CompleteArtifactUploadCommand(
                                setup.OrganizationId,
                                setup.Assessment.Id,
                                setup.Artifact.Id,
                                started.UploadSessionId,
                                started.ConcurrencyToken,
                                Actor())));

        Assert.Equal(
            "artifact.storage_quota.provenance.invalid",
            exception.Code);

        Assert.Equal(ArtifactUploadSessionStates.Completing,
            (await db.ArtifactUploadSessions.AsNoTracking().SingleAsync()).Status);
        Assert.Equal("Reserved",
            (await db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        Assert.Empty(db.ArtifactVersions);
        Assert.Empty(db.ArtifactFiles);
        Assert.Empty(db.ArtifactStorageAdmissionSettlements);
    }

    [Fact]
    public async Task Completion_CreatesQuarantinedVersion()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);

        var storage =
            new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var started =
            await CompleteSinglePartReceiptAsync(
                service,
                setup);

        var completed =
            await service.CompleteAsync(
                new CompleteArtifactUploadCommand(
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    started.UploadSessionId,
                    started.ConcurrencyToken,
                    Actor()));

        Assert.Equal(
            ArtifactStorageStates.Quarantined,
            completed.StorageState);

        var version =
            await db.ArtifactVersions
                .SingleAsync();

        Assert.Equal(
            ArtifactStorageStates.Quarantined,
            version.StorageState);
    }

    [Fact]
    public async Task Abort_DoesNotCreateArtifactVersion()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var started =
            await service.StartAsync(
                StartCommand(
                    setup,
                    bytes:
                        10));

        var aborted =
            await service.AbortAsync(
                new AbortArtifactUploadCommand(
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    started.UploadSessionId,
                    started.ConcurrencyToken,
                    Actor()));

        Assert.Equal(
            ArtifactUploadSessionStates.Aborted,
            aborted.Status);

        Assert.Empty(
            db.ArtifactVersions);

        Assert.Equal(1, storage.AbortCount);
        Assert.Equal(1, storage.DeleteCount);
        Assert.Equal("Released",
            (await db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    public async Task Completion_IsIdempotent()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var service =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var started =
            await CompleteSinglePartReceiptAsync(
                service,
                setup);

        var first =
            await service.CompleteAsync(
                new CompleteArtifactUploadCommand(
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    started.UploadSessionId,
                    started.ConcurrencyToken,
                    Actor()));

        var session =
            await db.ArtifactUploadSessions
                .AsNoTracking()
                .SingleAsync();

        var second =
            await service.CompleteAsync(
                new CompleteArtifactUploadCommand(
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    started.UploadSessionId,
                    session.ConcurrencyToken,
                    Actor()));

        Assert.Equal(
            first.ArtifactVersionId,
            second.ArtifactVersionId);

        Assert.Single(
            db.ArtifactVersions);
    }

    [Fact]
    public async Task QuarantinedVersion_CannotBeFinalized()
    {
        await using var db = CreateDb();
        var setup = await SetupAsync(db);
        var storage = new FakeStorage();

        var uploads =
            ArtifactUploadTestAdmission.CreateService(db, setup.OrganizationId, storage,
                Limits());

        var started =
            await CompleteSinglePartReceiptAsync(
                uploads,
                setup);

        var completed =
            await uploads.CompleteAsync(
                new CompleteArtifactUploadCommand(
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    started.UploadSessionId,
                    started.ConcurrencyToken,
                    Actor()));

        var artifact =
            await db.Artifacts.SingleAsync();

        artifact.Status =
            ArtifactLifecycleStates.Approved;

        await db.SaveChangesAsync();

        var lifecycle =
            new ArtifactLifecycleTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactLifecycleValidationException>(
                    () =>
                        lifecycle.FinalizeVersionAsync(
                            new FinalizeArtifactVersionCommand(
                                setup.Assessment.Id,
                                setup.Artifact.Id,
                                completed.ArtifactVersionId,
                                artifact.ConcurrencyToken,
                                Actor())));

        Assert.Equal(
            "artifact.lifecycle.storage_release_required",
            exception.Code);
    }

    private static async Task<
        ArtifactUploadSessionResult>
        CompleteSinglePartReceiptAsync(
            ArtifactUploadTenantService service,
            Setup setup)
    {
        var started =
            await service.StartAsync(
                StartCommand(
                    setup,
                    bytes:
                        10));

        return await service.RecordPartAsync(
            new RecordArtifactUploadPartCommand(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                started.UploadSessionId,
                1,
                10,
                new string('a', 64),
                "etag-1",
                Actor()));
    }

    private static StartArtifactUploadCommand StartCommand(
        Setup setup,
        long bytes = 10,
        Guid? operationId = null)
    {
        return new StartArtifactUploadCommand(
            setup.OrganizationId,
            setup.Assessment.Id,
            setup.Artifact.Id,
            operationId ?? Guid.NewGuid(),
            null,
            "evidence.pdf",
            "application/pdf",
            bytes,
            new string('a', 64),
            Actor());
    }

    private static ArtifactUploadLimits Limits()
    {
        return ArtifactUploadLimits.Default with
        {
            PartSizeBytes =
                10,

            TenantQuotaBytes =
                1_000,

            MaxBatchBytes =
                1_000
        };
    }

    private static async Task<Setup>
        SetupAsync(
            TenantDbContext db)
    {
        var assessment =
            new Assessment
            {
                Name =
                    "Upload Assessment",

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "2",

                AssessmentType =
                    "Self",

                Status =
                    "In Progress"
            };

        var artifact =
            new Artifact
            {
                AssessmentId =
                    assessment.Id,

                Name =
                    "Evidence",

                Status =
                    ArtifactLifecycleStates.Pending
            };

        db.AddRange(
            assessment,
            artifact);

        await db.SaveChangesAsync();

        return new Setup(
            Guid.NewGuid(),
            assessment,
            artifact);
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
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed record Setup(
        Guid OrganizationId,
        Assessment Assessment,
        Artifact Artifact);

    private sealed class FakeStorage
        : IArtifactObjectStorage
    {
        public int BeginCount { get; private set; }
        public int AbortCount { get; private set; }
        public int DeleteCount { get; private set; }

        public string CompletionSha256 { get; set; } =
            new string('a', 64);

        public Task<ArtifactObjectStorageSession>
            BeginAsync(
                ArtifactObjectStorageSessionRequest request,
                CancellationToken cancellationToken = default)
        {
            BeginCount++;

            return Task.FromResult(
                new ArtifactObjectStorageSession(
                    $"provider-{request.UploadSessionId:N}"));
        }

        public Task<ArtifactObjectStoragePartDestination>
            AuthorizePartAsync(
                ArtifactObjectStoragePartRequest request,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ArtifactObjectStoragePartDestination(
                    $"https://storage.invalid/{request.UploadSessionId:N}/{request.PartNumber}",
                    DateTime.UtcNow.AddMinutes(15),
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
                    CompletionSha256));
        }

        public Task AbortAsync(
            Guid organizationId,
            Guid uploadSessionId,
            string providerSessionId,
            string storageObjectKey,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AbortCount++;
            return Task.CompletedTask;
        }

        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DeleteCount++;
            return Task.FromResult(new ArtifactObjectStorageDeleteResult(request.StorageObjectKey, true));
        }
    }
}