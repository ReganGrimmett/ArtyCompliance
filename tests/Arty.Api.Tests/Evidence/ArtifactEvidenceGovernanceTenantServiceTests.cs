using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidenceGovernanceTenantServiceTests
{
    [Fact]
    public async Task
        MissingSettings_FailClosedWithoutReadSideMutation()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var result =
            await service.GetSettingsAsync(
                Guid.NewGuid());

        Assert.True(
            result.RequireArtifactQaApproval);

        Assert.True(
            result.HoldArtimationEvidenceForSecurityClearance);

        Assert.Null(
            result.DefaultRetentionDays);

        Assert.False(
            result.IsPersisted);

        Assert.Equal(
            0,
            await db
                .Set<
                    ArtifactEvidenceGovernanceSettings>()
                .CountAsync());
    }

    [Fact]
    public async Task
        SettingsUpdate_PreservesDelegatedActorAndTargetAudit()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var targetOrganizationId =
            Guid.NewGuid();

        var actorOrganizationId =
            Guid.NewGuid();

        var grantId =
            Guid.NewGuid();

        var actor =
            new DefinitionActorContext(
                Guid.NewGuid(),
                actorOrganizationId,
                "ProviderDelegated",
                "Consultant",
                grantId);

        var result =
            await service.UpdateSettingsAsync(
                new UpdateArtifactEvidenceGovernanceSettingsCommand(
                    targetOrganizationId,
                    RequireArtifactQaApproval:
                        false,
                    HoldArtimationEvidenceForSecurityClearance:
                        false,
                    DefaultRetentionDays:
                        365,
                    ExpectedConcurrencyToken:
                        null,
                    actor));

        Assert.False(
            result.RequireArtifactQaApproval);

        Assert.False(
            result.HoldArtimationEvidenceForSecurityClearance);

        Assert.Equal(
            365,
            result.DefaultRetentionDays);

        Assert.True(
            result.IsPersisted);

        var audit =
            Assert.Single(
                await db
                    .Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .ToListAsync());

        Assert.Equal(
            targetOrganizationId,
            audit.TargetOrganizationId);

        Assert.Equal(
            actorOrganizationId,
            audit.ActorOrganizationId);

        Assert.Equal(
            grantId,
            audit.AccessGrantId);

        Assert.Equal(
            "ProviderDelegated",
            audit.AccessPath);
    }

    [Fact]
    public async Task
        AssessmentQaOverride_WinsOverOrganizationDefault()
    {
        await using var db =
            CreateDb();

        var setup =
            await CreateEvidenceAsync(
                db);

        setup.Assessment
            .RequireArtifactQaApproval =
                true;

        await db.SaveChangesAsync();

        db.Set<
                ArtifactEvidenceGovernanceSettings>()
            .Add(
                new ArtifactEvidenceGovernanceSettings
                {
                    RequireArtifactQaApproval =
                        false
                });

        await db.SaveChangesAsync();

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var result =
            await service.ResolveQaPolicyAsync(
                setup.TargetOrganizationId,
                setup.Assessment.Id);

        Assert.True(
            result.RequireQaApproval);

        Assert.True(
            result.AssessmentOverride);

        Assert.False(
            result.OrganizationDefault);
    }

    [Fact]
    public async Task
        MissingRetentionPolicy_IsIndefinite()
    {
        await using var db =
            CreateDb();

        var setup =
            await CreateEvidenceAsync(
                db);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var retention =
            await service.GetRetentionAsync(
                setup.TargetOrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id);

        Assert.False(
            retention.HasExplicitPolicy);

        Assert.Null(
            retention.RetainUntilUtc);

        Assert.False(
            retention.LegalHold);

        var decision =
            await service.EvaluateRetentionAsync(
                setup.TargetOrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow);

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .RetentionIndefinite,
            decision.Code);
    }

    [Fact]
    public async Task
        LegalHold_RequiresReason()
    {
        await using var db =
            CreateDb();

        var setup =
            await CreateEvidenceAsync(
                db);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceGovernanceValidationException>(
                () =>
                    service.SetRetentionAsync(
                        new SetArtifactEvidenceRetentionCommand(
                            setup.TargetOrganizationId,
                            setup.Assessment.Id,
                            setup.Artifact.Id,
                            setup.Version.Id,
                            DateTime.UtcNow
                                .AddDays(90),
                            LegalHold:
                                true,
                            LegalHoldReason:
                                null,
                            ExpectedConcurrencyToken:
                                null,
                            DirectActor(
                                setup.TargetOrganizationId))));

        Assert.Equal(
            "artifact.evidence.legal_hold_reason_required",
            exception.Code);
    }

    [Fact]
    public async Task
        RetentionWrite_PersistsExactScopeAndLegalHoldAudit()
    {
        await using var db =
            CreateDb();

        var setup =
            await CreateEvidenceAsync(
                db);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        var deadline =
            DateTime.UtcNow
                .AddDays(365);

        var result =
            await service.SetRetentionAsync(
                new SetArtifactEvidenceRetentionCommand(
                    setup.TargetOrganizationId,
                    setup.Assessment.Id,
                    setup.Artifact.Id,
                    setup.Version.Id,
                    deadline,
                    LegalHold:
                        true,
                    LegalHoldReason:
                        "Regulatory preservation",
                    ExpectedConcurrencyToken:
                        null,
                    DirectActor(
                        setup.TargetOrganizationId)));

        Assert.True(
            result.HasExplicitPolicy);

        Assert.True(
            result.LegalHold);

        Assert.Equal(
            setup.Assessment.Id,
            result.AssessmentId);

        Assert.Equal(
            setup.Artifact.Id,
            result.ArtifactId);

        Assert.Equal(
            setup.Version.Id,
            result.ArtifactVersionId);

        var audit =
            Assert.Single(
                await db
                    .Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .Where(
                        x =>
                            x.ArtifactVersionId ==
                            setup.Version.Id)
                    .ToListAsync());

        Assert.Equal(
            ArtifactEvidenceGovernanceEventTypes
                .LegalHoldSet,
            audit.EventType);

        var decision =
            await service.EvaluateRetentionAsync(
                setup.TargetOrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                deadline.AddDays(1));

        Assert.False(
            decision.Allowed);

        Assert.Equal(
            ArtifactEvidenceDecisionCodes
                .LegalHold,
            decision.Code);
    }

    [Fact]
    public async Task
        ExistingRetentionPolicy_RequiresConcurrencyToken()
    {
        await using var db =
            CreateDb();

        var setup =
            await CreateEvidenceAsync(
                db);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        await service.SetRetentionAsync(
            new SetArtifactEvidenceRetentionCommand(
                setup.TargetOrganizationId,
                setup.Assessment.Id,
                setup.Artifact.Id,
                setup.Version.Id,
                DateTime.UtcNow
                    .AddDays(30),
                LegalHold:
                    false,
                LegalHoldReason:
                    null,
                ExpectedConcurrencyToken:
                    null,
                DirectActor(
                    setup.TargetOrganizationId)));

        await Assert.ThrowsAsync<
            ArtifactEvidenceGovernanceConcurrencyException>(
            () =>
                service.SetRetentionAsync(
                    new SetArtifactEvidenceRetentionCommand(
                        setup.TargetOrganizationId,
                        setup.Assessment.Id,
                        setup.Artifact.Id,
                        setup.Version.Id,
                        DateTime.UtcNow
                            .AddDays(60),
                        LegalHold:
                            false,
                        LegalHoldReason:
                            null,
                        ExpectedConcurrencyToken:
                            null,
                        DirectActor(
                            setup.TargetOrganizationId))));
    }

    private static async Task<EvidenceSetup>
        CreateEvidenceAsync(
            TenantDbContext db)
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Name =
                    "Evidence Governance Assessment",

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "Rev. 2",

                AssessmentType =
                    "Internal",

                CreationMode =
                    "StartClean"
            };

        var artifact =
            new Artifact
            {
                AssessmentId =
                    assessment.Id,

                Name =
                    "Access Control Evidence",

                Status =
                    "Pending"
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
                    $"test/{Guid.NewGuid():N}",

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
                        .AddMinutes(-5)
            };

        db.AddRange(
            assessment,
            artifact,
            version);

        await db.SaveChangesAsync();

        return new EvidenceSetup(
            targetOrganizationId,
            assessment,
            artifact,
            version);
    }

    private static DefinitionActorContext
        DirectActor(
            Guid organizationId)
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            organizationId,
            "DirectMember",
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
        Guid TargetOrganizationId,
        Assessment Assessment,
        Artifact Artifact,
        ArtifactVersion Version);
}
