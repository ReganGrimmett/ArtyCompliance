using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidenceSecureAccessTenantServiceTests
{
    [Fact]
    public async Task
        ApprovedReleasedCleanEvidence_IsDownloadableWhenQaRequired()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                artifactStatus:
                    ArtifactLifecycleStates.Approved,
                organizationQaRequired:
                    true);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await service.EvaluateDownloadAsync(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow);

        Assert.True(
            decision.Allowed);
    }

    [Fact]
    public async Task
        PendingEvidence_IsDeniedWhenQaRequired()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                artifactStatus:
                    ArtifactLifecycleStates.Pending,
                organizationQaRequired:
                    true);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await service.EvaluateDownloadAsync(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow);

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .QaApprovalRequired,
            decision.Code);
    }

    [Fact]
    public async Task
        PendingEvidence_IsDownloadableWhenQaExplicitlyDisabled()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                artifactStatus:
                    ArtifactLifecycleStates.Pending,
                organizationQaRequired:
                    false);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await service.EvaluateDownloadAsync(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow);

        Assert.True(
            decision.Allowed);
    }

    [Fact]
    public async Task
        RejectedEvidence_RemainsDeniedWhenQaDisabled()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                artifactStatus:
                    ArtifactLifecycleStates.Rejected,
                organizationQaRequired:
                    false);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await service.EvaluateDownloadAsync(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow);

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .GovernedStateRequired,
            decision.Code);
    }

    [Fact]
    public async Task
        MissingCleanScan_FailsClosed()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                artifactStatus:
                    ArtifactLifecycleStates.Approved,
                organizationQaRequired:
                    true,
                createScan:
                    false);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await service.EvaluateDownloadAsync(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow);

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .MalwareNotClean,
            decision.Code);
    }

    [Fact]
    public async Task
        ScannerIdentityMismatch_FailsClosed()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                artifactStatus:
                    ArtifactLifecycleStates.Approved,
                organizationQaRequired:
                    true,
                verifiedSha256:
                    new string(
                        'b',
                        64));

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await service.EvaluateDownloadAsync(
                setup.OrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow);

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .MalwareNotClean,
            decision.Code);
    }

    [Fact]
    public async Task
        ExternalVisibility_RequiresApprovedOrFinalizedState()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                artifactStatus:
                    ArtifactLifecycleStates.Pending,
                organizationQaRequired:
                    false);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var decision =
            await service
                .EvaluateExternalVisibilityAsync(
                    setup.OrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Version.Id,
                    DateTime.UtcNow);

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .GovernedStateRequired,
            decision.Code);
    }

    private static async Task<EvidenceSetup>
        SeedAsync(
            TenantDbContext db,
            string artifactStatus,
            bool organizationQaRequired,
            bool createScan = true,
            string? verifiedSha256 = null)
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Name =
                    "Secure Evidence Access",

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
                    null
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

                LifecycleState =
                    ArtifactVersionLifecycleStates
                        .Draft,

                StorageState =
                    ArtifactStorageStates.Released,

                FileName =
                    "evidence.pdf",

                StorageObjectKey =
                    $"released/{Guid.NewGuid():N}",

                ContentType =
                    "application/pdf",

                FileSizeBytes =
                    1024,

                Sha256Hash =
                    new string(
                        'a',
                        64),

                CreatedAtUtc =
                    DateTime.UtcNow
                        .AddMinutes(-10),

                ExpiresAtUtc =
                    DateTime.UtcNow
                        .AddDays(30)
            };

        db.AddRange(
            assessment,
            artifact,
            version);

        db.Set<
                ArtifactEvidenceGovernanceSettings>()
            .Add(
                new ArtifactEvidenceGovernanceSettings
                {
                    RequireArtifactQaApproval =
                        organizationQaRequired
                });

        await db.SaveChangesAsync();

        if (createScan)
        {
            var now =
                DateTime.UtcNow;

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

                    ProviderScanId =
                        $"scan-{Guid.NewGuid():N}",

                    Status =
                        ArtifactMalwareScanStates
                            .Clean,

                    EngineName =
                        "TestScanner",

                    EngineVersion =
                        "1.0",

                    SignatureVersion =
                        "2026.08.16",

                    VerifiedStorageObjectKey =
                        version.StorageObjectKey,

                    VerifiedBytes =
                        version.FileSizeBytes,

                    VerifiedSha256 =
                        verifiedSha256 ??
                        version.Sha256Hash,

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
        }

        return new EvidenceSetup(
            organizationId,
            assessment,
            artifact,
            version);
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
        ArtifactVersion Version);
}