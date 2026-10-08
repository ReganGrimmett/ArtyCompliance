using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidenceDownloadTenantServiceTests
{
    [Fact]
    public async Task
        EligibleDirectEvidence_AuthorizesServerDerivedObjectAndAuditsSafely()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                ArtifactLifecycleStates.Approved);

        var storage =
            new FakeStorage(
                setup.NowUtc);

        var service =
            new ArtifactEvidenceDownloadTenantService(
                db,
                storage);

        var actor =
            DirectActor(
                setup.OrganizationId);

        var result =
            await service.AuthorizeAsync(
                new
                    AuthorizeArtifactEvidenceDownloadCommand(
                        setup.OrganizationId,
                        setup.Assessment.Id,
                        setup.Artifact.Id,
                        setup.Version.Id,
                        RequireExternalVisibility:
                            false,
                        setup.NowUtc,
                        actor));

        Assert.Equal(
            1,
            storage.DownloadInvocationCount);

        var storageRequest =
            Assert.IsType<
                ArtifactObjectStorageDownloadRequest>(
                    storage.LastDownloadRequest);

        Assert.Equal(
            setup.OrganizationId,
            storageRequest.OrganizationId);

        Assert.Equal(
            setup.Version.StorageObjectKey,
            storageRequest.StorageObjectKey);

        Assert.Equal(
            setup.Version.FileName,
            storageRequest.FileName);

        Assert.Equal(
            setup.Version.ContentType,
            storageRequest.ContentType);

        Assert.Equal(
            setup.Version.FileSizeBytes,
            storageRequest.ExpectedBytes);

        Assert.Equal(
            setup.Version.Sha256Hash,
            storageRequest.ExpectedSha256);

        Assert.Equal(
            TimeSpan.FromMinutes(5),
            storageRequest.Lifetime);

        Assert.Equal(
            storage.DownloadUri,
            result.DownloadUri);

        Assert.Equal(
            setup.Version.FileName,
            result.FileName);

        Assert.Equal(
            "secret-header",
            result.RequiredHeaders[
                "x-download-secret"]);

        var audit =
            Assert.Single(
                await db
                    .Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .Where(
                        x =>
                            x.EventType ==
                            ArtifactEvidenceGovernanceEventTypes
                                .DownloadAuthorized)
                    .ToListAsync());

        Assert.Equal(
            actor.UserId,
            audit.UserId);

        Assert.Equal(
            setup.OrganizationId,
            audit.ActorOrganizationId);

        Assert.Equal(
            setup.OrganizationId,
            audit.TargetOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            audit.AccessPath);

        Assert.DoesNotContain(
            setup.Version.StorageObjectKey,
            audit.DetailsJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "secret-token",
            audit.DetailsJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "secret-header",
            audit.DetailsJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "DownloadUri",
            audit.DetailsJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "RequiredHeaders",
            audit.DetailsJson,
            StringComparison.Ordinal);

        Assert.Contains(
            setup.Version.FileName,
            audit.DetailsJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        OrganizationArtifactCollectedForAssessment_AuthorizesFromExactScanScope()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                ArtifactLifecycleStates.Approved);

        var legacy =
            new Assessment
            {
                Name =
                    "Legacy Artifact anchor"
            };

        db.Assessments.Add(
            legacy);

        setup.Artifact.AssessmentId =
            legacy.Id;

        await db.SaveChangesAsync();

        var storage =
            new FakeStorage(
                setup.NowUtc);

        var result =
            await new ArtifactEvidenceDownloadTenantService(
                    db,
                    storage)
                .AuthorizeAsync(
                    new AuthorizeArtifactEvidenceDownloadCommand(
                        setup.OrganizationId,
                        setup.Assessment.Id,
                        setup.Artifact.Id,
                        setup.Version.Id,
                        RequireExternalVisibility: false,
                        setup.NowUtc,
                        DirectActor(
                            setup.OrganizationId)));

        Assert.Equal(
            setup.Version.FileName,
            result.FileName);

        Assert.Equal(
            1,
            storage.DownloadInvocationCount);
    }

    [Fact]
    public async Task
        CanonicalArtifactOwnedByAnotherTarget_DoesNotGrantDownload()
    {
        await using var db = CreateDb();
        var setup = await SeedAsync(db, ArtifactLifecycleStates.Approved);
        setup.Artifact.OwnerOrganizationId = Guid.NewGuid();
        await db.SaveChangesAsync();

        var storage = new FakeStorage(setup.NowUtc);
        await Assert.ThrowsAsync<ArtifactEvidenceGovernanceValidationException>(() =>
            new ArtifactEvidenceDownloadTenantService(db, storage).AuthorizeAsync(
                new AuthorizeArtifactEvidenceDownloadCommand(setup.OrganizationId, setup.Assessment.Id,
                    setup.Artifact.Id, setup.Version.Id, RequireExternalVisibility: false, setup.NowUtc,
                    DirectActor(setup.OrganizationId))));
        Assert.Equal(0, storage.DownloadInvocationCount);
    }
    [Fact]
    public async Task
        OrganizationArtifactScanForAnotherAssessment_DoesNotGrantDownload()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                ArtifactLifecycleStates.Approved);

        var legacy =
            new Assessment
            {
                Name =
                    "Legacy Artifact anchor"
            };

        var unrelated =
            new Assessment
            {
                Name =
                    "Unrelated Assessment"
            };

        db.Assessments.AddRange(
            legacy,
            unrelated);

        setup.Artifact.AssessmentId =
            legacy.Id;

        await db.SaveChangesAsync();

        var storage =
            new FakeStorage(
                setup.NowUtc);

        await Assert.ThrowsAsync<
            ArtifactEvidenceGovernanceValidationException>(
                () =>
                    new ArtifactEvidenceDownloadTenantService(
                            db,
                            storage)
                        .AuthorizeAsync(
                            new AuthorizeArtifactEvidenceDownloadCommand(
                                setup.OrganizationId,
                                unrelated.Id,
                                setup.Artifact.Id,
                                setup.Version.Id,
                                RequireExternalVisibility: false,
                                setup.NowUtc,
                                DirectActor(
                                    setup.OrganizationId))));

        Assert.Equal(
            0,
            storage.DownloadInvocationCount);
    }

    [Fact]
    public async Task
        ReleasedEvidence_AuthorizesDirectDownloadWhileQaReviewIsPending()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                ArtifactLifecycleStates.Pending);

        var storage =
            new FakeStorage(
                setup.NowUtc);

        var result =
            await new ArtifactEvidenceDownloadTenantService(
                    db,
                    storage)
                .AuthorizeAsync(
                    new AuthorizeArtifactEvidenceDownloadCommand(
                        setup.OrganizationId,
                        setup.Assessment.Id,
                        setup.Artifact.Id,
                        setup.Version.Id,
                        RequireExternalVisibility: false,
                        setup.NowUtc,
                        DirectActor(setup.OrganizationId)));

        Assert.Equal(storage.DownloadUri, result.DownloadUri);
        Assert.Equal(1, storage.DownloadInvocationCount);
        Assert.Single(
            await db.Set<ArtifactEvidenceGovernanceAuditEvent>()
                .Where(x => x.EventType == ArtifactEvidenceGovernanceEventTypes.DownloadAuthorized)
                .ToListAsync());
    }

    [Fact]
    public async Task
        InsecureProviderUri_FailsClosed()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                ArtifactLifecycleStates.Approved);

        var storage =
            new FakeStorage(
                setup.NowUtc)
            {
                DownloadUri =
                    "http://storage.invalid/download?sig=secret-token"
            };

        var service =
            new ArtifactEvidenceDownloadTenantService(
                db,
                storage);

        await Assert.ThrowsAsync<
            ArtifactEvidenceDownloadAuthorizationException>(
                () =>
                    service.AuthorizeAsync(
                        new
                            AuthorizeArtifactEvidenceDownloadCommand(
                                setup.OrganizationId,
                                setup.Assessment.Id,
                                setup.Artifact.Id,
                                setup.Version.Id,
                                RequireExternalVisibility:
                                    false,
                                setup.NowUtc,
                                DirectActor(
                                    setup.OrganizationId))));

        Assert.Equal(
            1,
            storage.DownloadInvocationCount);

        Assert.Empty(
            await db
                .Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .Where(
                    x =>
                        x.EventType ==
                        ArtifactEvidenceGovernanceEventTypes
                            .DownloadAuthorized)
                .ToListAsync());
    }

    [Fact]
    public async Task
        ExcessiveProviderLifetime_FailsClosed()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                ArtifactLifecycleStates.Approved);

        var storage =
            new FakeStorage(
                setup.NowUtc)
            {
                ExpiresAtUtc =
                    setup.NowUtc.AddMinutes(15)
            };

        var service =
            new ArtifactEvidenceDownloadTenantService(
                db,
                storage);

        await Assert.ThrowsAsync<
            ArtifactEvidenceDownloadAuthorizationException>(
                () =>
                    service.AuthorizeAsync(
                        new
                            AuthorizeArtifactEvidenceDownloadCommand(
                                setup.OrganizationId,
                                setup.Assessment.Id,
                                setup.Artifact.Id,
                                setup.Version.Id,
                                RequireExternalVisibility:
                                    false,
                                setup.NowUtc,
                                DirectActor(
                                    setup.OrganizationId))));

        Assert.Equal(
            1,
            storage.DownloadInvocationCount);

        Assert.Empty(
            await db
                .Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .Where(
                    x =>
                        x.EventType ==
                        ArtifactEvidenceGovernanceEventTypes
                            .DownloadAuthorized)
                .ToListAsync());
    }

    private static async Task<EvidenceSetup>
        SeedAsync(
            TenantDbContext db,
            string artifactStatus)
    {
        var nowUtc =
            new DateTime(
                2026,
                8,
                16,
                20,
                0,
                0,
                DateTimeKind.Utc);

        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Name =
                    "Secure Evidence Download Assessment",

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

        var artifact =
            new Artifact
            {
                AssessmentId =
                    assessment.Id,

                Name =
                    "Secure Evidence",

                Status =
                    artifactStatus
            };

        var version =
            new ArtifactVersion
            {
                ArtifactId =
                    artifact.Id,

                VersionNumber =
                    1,

                FileName =
                    "evidence.pdf",

                StorageObjectKey =
                    $"evidence/{Guid.NewGuid():N}",

                ContentType =
                    "application/pdf",

                FileSizeBytes =
                    1024,

                Sha256Hash =
                    new string(
                        'a',
                        64),

                LifecycleState =
                    ArtifactVersionLifecycleStates.Draft,

                StorageState =
                    ArtifactStorageStates.Released,

                EvidenceObservedAtUtc =
                    nowUtc.AddMinutes(-10),

                FreshUntilUtc =
                    nowUtc.AddDays(1),

                ExpiresAtUtc =
                    nowUtc.AddDays(1),

                CreatedAtUtc =
                    nowUtc.AddMinutes(-10)
            };

        artifact.CurrentVersionId =
            version.Id;

        db.AddRange(
            assessment,
            artifact,
            version);

        db.ArtifactMalwareScans.Add(
            new ArtifactMalwareScan
            {
                OrganizationId =
                    organizationId,

                AssessmentId =
                    assessment.Id,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    version.Id,

                AttemptNumber =
                    1,

                Status =
                    ArtifactMalwareScanStates.Clean,

                VerifiedStorageObjectKey =
                    version.StorageObjectKey,

                VerifiedBytes =
                    version.FileSizeBytes,

                VerifiedSha256 =
                    version.Sha256Hash,

                CompletedAtUtc =
                    nowUtc.AddMinutes(-1)
            });

        await db.SaveChangesAsync();

        return new EvidenceSetup(
            organizationId,
            assessment,
            artifact,
            version,
            nowUtc);
    }

    private static DefinitionActorContext
        DirectActor(
            Guid organizationId)
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            organizationId,
            AccessPath.DirectMember.ToString(),
            null,
            null);
    }

    private static TenantDbContext
        CreateDb()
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
        Assessment Assessment,
        Artifact Artifact,
        ArtifactVersion Version,
        DateTime NowUtc);

    private sealed class FakeStorage
        : IArtifactObjectStorage
    {
        public FakeStorage(
            DateTime nowUtc)
        {
            ExpiresAtUtc =
                nowUtc.AddMinutes(4);
        }

        public int DownloadInvocationCount
        {
            get;
            private set;
        }

        public ArtifactObjectStorageDownloadRequest?
            LastDownloadRequest
        {
            get;
            private set;
        }

        public string DownloadUri { get; set; } =
            "https://storage.invalid/download?sig=secret-token";

        public DateTime ExpiresAtUtc { get; set; }

        public Task<
            ArtifactObjectStorageDownloadAuthorization>
            AuthorizeDownloadAsync(
                ArtifactObjectStorageDownloadRequest request,
                CancellationToken cancellationToken = default)
        {
            DownloadInvocationCount++;

            LastDownloadRequest =
                request;

            return Task.FromResult(
                new
                    ArtifactObjectStorageDownloadAuthorization(
                        DownloadUri,
                        ExpiresAtUtc,
                        new Dictionary<string, string>
                        {
                            ["x-download-secret"] =
                                "secret-header"
                        }));
        }

        public Task<ArtifactObjectStorageSession>
            BeginAsync(
                ArtifactObjectStorageSessionRequest request,
                CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<
            ArtifactObjectStoragePartDestination>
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
