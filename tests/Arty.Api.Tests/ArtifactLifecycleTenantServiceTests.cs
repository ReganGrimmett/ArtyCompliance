using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactLifecycleTenantServiceTests
{
    [Fact]
    public async Task ReviewAndApproval_FollowControlledStateMachine()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        var service =
            new ArtifactLifecycleTenantService(
                db);

        var review =
            await service.TransitionAsync(
                new ArtifactLifecycleTransitionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Artifact.ConcurrencyToken,
                    ArtifactLifecycleStates.InReview,
                    null,
                    Actor()));

        var approval =
            await service.TransitionAsync(
                new ArtifactLifecycleTransitionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    review.ConcurrencyToken,
                    ArtifactLifecycleStates.Approved,
                    null,
                    Actor()));

        Assert.Equal(
            ArtifactLifecycleStates.Approved,
            approval.Status);
    }

    [Fact]
    public async Task Finalization_RequiresApprovedArtifact()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        var service =
            new ArtifactLifecycleTenantService(
                db);

        await Assert.ThrowsAsync<
            ArtifactLifecycleValidationException>(
                () =>
                    service.FinalizeVersionAsync(
                        new FinalizeArtifactVersionCommand(
                            setup.Assessment.Id,
                            setup.Artifact.Id,
                            setup.Version.Id,
                            setup.Artifact.ConcurrencyToken,
                            Actor())));
    }

    [Fact]
    public async Task Finalization_PreservesExactCurrentVersion()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        var service =
            new ArtifactLifecycleTenantService(
                db);

        var review =
            await service.TransitionAsync(
                new ArtifactLifecycleTransitionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Artifact.ConcurrencyToken,
                    ArtifactLifecycleStates.InReview,
                    null,
                    Actor()));

        var approved =
            await service.TransitionAsync(
                new ArtifactLifecycleTransitionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    review.ConcurrencyToken,
                    ArtifactLifecycleStates.Approved,
                    null,
                    Actor()));

        var finalized =
            await service.FinalizeVersionAsync(
                new FinalizeArtifactVersionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Version.Id,
                    approved.ConcurrencyToken,
                    Actor()));

        Assert.Equal(
            ArtifactVersionLifecycleStates.Finalized,
            finalized.LifecycleState);

        var artifact =
            await db.Artifacts.SingleAsync();

        Assert.Equal(
            setup.Version.Id,
            artifact.CurrentFinalizedVersionId);
    }

    [Fact]
    public async Task Replacement_PreservesSupersededVersion()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        var service =
            new ArtifactLifecycleTenantService(
                db);

        var replacement =
            await service.ReplaceVersionAsync(
                new ReplaceArtifactVersionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Artifact.ConcurrencyToken,
                    setup.Version.Id,
                    "replacement.json",
                    "evidence/replacement.json",
                    "application/json",
                    15,
                    new string(
                        'b',
                        64),
                    null,
                    null,
                    DateTime.UtcNow,
                    DateTime.UtcNow.AddDays(30),
                    DateTime.UtcNow.AddDays(60),
                    "Evidence refreshed.",
                    Actor()));

        Assert.Equal(
            setup.Version.Id,
            replacement.ReplacesVersionId);

        Assert.Equal(
            2,
            await db.ArtifactVersions.CountAsync());

        Assert.NotNull(
            await db.ArtifactVersions.FindAsync(
                setup.Version.Id));
    }

    [Fact]
    public async Task StaleConcurrencyToken_IsRejected()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        var service =
            new ArtifactLifecycleTenantService(
                db);

        await Assert.ThrowsAsync<
            ArtifactLifecycleConcurrencyException>(
                () =>
                    service.TransitionAsync(
                        new ArtifactLifecycleTransitionCommand(
                            setup.Assessment.Id,
                            setup.Artifact.Id,
                            Guid.NewGuid(),
                            ArtifactLifecycleStates.InReview,
                            null,
                            Actor())));
    }

    [Fact]
    public async Task ArchiveAndRestore_PreservePriorState()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        var service =
            new ArtifactLifecycleTenantService(
                db);

        var archived =
            await service.ArchiveAsync(
                new ArchiveArtifactCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Artifact.ConcurrencyToken,
                    "Historical evidence.",
                    Actor()));

        Assert.True(
            archived.IsArchived);

        var archivedEntity =
            await db.Artifacts
                .SingleAsync();

        Assert.True(
            archivedEntity.IsArchived);

        Assert.False(
            archivedEntity.IsDeleted);

        Assert.Null(
            archivedEntity.DeletedAtUtc);

        var restored =
            await service.RestoreAsync(
                new RestoreArtifactCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    archived.ConcurrencyToken,
                    Actor()));

        Assert.False(
            restored.IsArchived);

        Assert.Equal(
            ArtifactLifecycleStates.Pending,
            restored.Status);
    }

    [Fact]
    public async Task ExpiredVersion_CannotBeFinalized()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        setup.Version.EvidenceObservedAtUtc =
            DateTime.UtcNow.AddDays(-30);

        setup.Version.FreshUntilUtc =
            DateTime.UtcNow.AddDays(-20);

        setup.Version.ExpiresAtUtc =
            DateTime.UtcNow.AddDays(-1);

        await db.SaveChangesAsync();

        var service =
            new ArtifactLifecycleTenantService(
                db);

        var review =
            await service.TransitionAsync(
                new ArtifactLifecycleTransitionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Artifact.ConcurrencyToken,
                    ArtifactLifecycleStates.InReview,
                    null,
                    Actor()));

        var approved =
            await service.TransitionAsync(
                new ArtifactLifecycleTransitionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    review.ConcurrencyToken,
                    ArtifactLifecycleStates.Approved,
                    null,
                    Actor()));

        var exception =
            await Assert.ThrowsAsync<
                ArtifactLifecycleValidationException>(
                    () =>
                        service.FinalizeVersionAsync(
                            new FinalizeArtifactVersionCommand(
                                setup.Assessment.Id,
                                setup.Artifact.Id,
                                setup.Version.Id,
                                approved.ConcurrencyToken,
                                Actor())));

        Assert.Equal(
            "artifact.lifecycle.expired_version",
            exception.Code);
    }

    [Fact]
    public async Task FinalizedVersionBinding_IsIdempotent()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        setup.Artifact.Status =
            ArtifactLifecycleStates.Approved;

        await db.SaveChangesAsync();

        var service =
            new ArtifactLifecycleTenantService(
                db);

        await service.FinalizeVersionAsync(
            new FinalizeArtifactVersionCommand(
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                setup.Artifact.ConcurrencyToken,
                Actor()));

        var command =
            new BindArtifactVersionCommand(
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                null,
                ArtifactBindingTypes.AssessmentEvidence,
                Actor());

        var first =
            await service.BindVersionAsync(
                command);

        var second =
            await service.BindVersionAsync(
                command);

        Assert.Equal(
            first,
            second);

        Assert.Single(
            db.AssessmentArtifactVersionBindings);
    }

    [Fact]
    public async Task
        Finalization_QaDisabled_AllowsPendingReleasedVersion()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        setup.Assessment
            .RequireArtifactQaApproval =
                false;

        await db.SaveChangesAsync();

        Assert.Equal(
            ArtifactLifecycleStates.Pending,
            setup.Artifact.Status);

        Assert.Equal(
            ArtifactStorageStates.Released,
            setup.Version.StorageState);

        var service =
            new ArtifactLifecycleTenantService(
                db);

        var result =
            await service.FinalizeVersionAsync(
                new FinalizeArtifactVersionCommand(
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Version.Id,
                    setup.Artifact.ConcurrencyToken,
                    Actor()));

        Assert.Equal(
            ArtifactVersionLifecycleStates.Finalized,
            result.LifecycleState);

        var artifact =
            await db.Artifacts
                .SingleAsync(
                    x =>
                        x.Id ==
                        setup.Artifact.Id);

        Assert.Equal(
            ArtifactLifecycleStates.Finalized,
            artifact.Status);

        Assert.Equal(
            setup.Version.Id,
            artifact.CurrentFinalizedVersionId);
    }

    [Fact]
    public async Task
        Finalization_QaDisabled_DoesNotBypassRejectedState()
    {
        await using var db =
            CreateDb();

        var setup =
            await SetupAsync(
                db);

        setup.Assessment
            .RequireArtifactQaApproval =
                false;

        setup.Artifact.Status =
            ArtifactLifecycleStates.Rejected;

        await db.SaveChangesAsync();

        var service =
            new ArtifactLifecycleTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactLifecycleValidationException>(
                () =>
                    service.FinalizeVersionAsync(
                        new FinalizeArtifactVersionCommand(
                            setup.Assessment.Id,
                            setup.Artifact.Id,
                            setup.Version.Id,
                            setup.Artifact.ConcurrencyToken,
                            Actor())));

        Assert.Equal(
            "artifact.lifecycle.governed_state_required",
            exception.Code);
    }
    private static async Task<Setup>
        SetupAsync(
            TenantDbContext db)
    {
        var assessment =
            new Assessment
            {
                Name =
                    "Lifecycle Test",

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

        var version =
            new ArtifactVersion
            {
                ArtifactId =
                    artifact.Id,

                VersionNumber =
                    1,

                LifecycleState =
                    ArtifactVersionLifecycleStates.Draft,

                FileName =
                    "evidence.json",

                StorageObjectKey =
                    "evidence/evidence.json",

                ContentType =
                    "application/json",

                FileSizeBytes =
                    10,

                Sha256Hash =
                    new string(
                        'a',
                        64),

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        artifact.CurrentVersionId =
            version.Id;

        db.AddRange(
            assessment,
            artifact,
            version);

        await db.SaveChangesAsync();

        return new Setup(
            assessment,
            artifact,
            version);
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
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed record Setup(
        Assessment Assessment,
        Artifact Artifact,
        ArtifactVersion Version);
}
