using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactOverviewProjectionTenantServiceTests
{
    [Fact]
    public async Task
        GetAsync_EnrichesAssessmentUsageAndRecentActivity()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifactId =
            Guid.NewGuid();

        var assessmentId =
            Guid.NewGuid();

        var linkedAtUtc =
            new DateTime(
                2026,
                9,
                5,
                15,
                0,
                0,
                DateTimeKind.Utc);

        var associationUpdatedAtUtc =
            linkedAtUtc.AddHours(
                1);

        var assessmentUpdatedAtUtc =
            linkedAtUtc.AddHours(
                2);

        var artifact =
            new Artifact
            {
                Id =
                    artifactId,

                OwnerOrganizationId =
                    organizationId,

                OwnershipKind =
                    "Organization",

                AccessClassification =
                    "Standard",

                Name =
                    "Access Review Export",

                ArtifactType =
                    "Report",

                CollectionMethod =
                    "Manual",

                SourceType =
                    "Manual",

                Status =
                    "Pending",

                MetadataJson =
                    "{}",

                ProvenanceJson =
                    "{}",

                CreatedAtUtc =
                    linkedAtUtc.AddDays(
                        -20),

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var assessment =
            new Assessment
            {
                Id =
                    assessmentId,

                Name =
                    "CMMC Level 2 Assessment",

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "2.0",

                AssessmentType =
                    "C3PAO",

                Status =
                    "In Progress",

                WorkflowState =
                    "In Progress",

                ArtifactDueDate =
                    linkedAtUtc.AddDays(
                        10),

                CreatedAtUtc =
                    linkedAtUtc.AddDays(
                        -30),

                UpdatedAtUtc =
                    assessmentUpdatedAtUtc
            };

        var association =
            new AssessmentArtifactAssociation
            {
                Id =
                    Guid.NewGuid(),

                AssessmentId =
                    assessmentId,

                ArtifactId =
                    artifactId,

                ArtifactVersionId =
                    null,

                ArtifactOwnerOrganizationId =
                    organizationId,

                OwnershipKindSnapshot =
                    "Organization",

                ArtifactNameSnapshot =
                    artifact.Name,

                RelationshipType =
                    "AssessmentEvidence",

                IsActive =
                    true,

                LinkedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    organizationId,

                AccessPath =
                    "DirectMember",

                LinkedAtUtc =
                    linkedAtUtc,

                UpdatedAtUtc =
                    associationUpdatedAtUtc,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Artifacts.Add(
            artifact);

        db.Assessments.Add(
            assessment);

        db.AssessmentArtifactAssociations.Add(
            association);

        db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .AddRange(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        "artifact.organization.created",

                    ArtifactId =
                        artifactId,

                    UserId =
                        Guid.NewGuid(),

                    ActorOrganizationId =
                        organizationId,

                    TargetOrganizationId =
                        organizationId,

                    AccessPath =
                        "DirectMember",

                    Designation =
                        "Artifact Owner",

                    OccurredAtUtc =
                        linkedAtUtc
                            .AddMinutes(
                                -10)
                },
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        "artifact.assessment.linked",

                    AssessmentId =
                        assessmentId,

                    ArtifactId =
                        artifactId,

                    UserId =
                        Guid.NewGuid(),

                    ActorOrganizationId =
                        organizationId,

                    TargetOrganizationId =
                        organizationId,

                    AccessPath =
                        "DirectMember",

                    Designation =
                        "Artifact Owner",

                    OccurredAtUtc =
                        linkedAtUtc
                });

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var result =
            await service.GetAsync(
                organizationId,
                artifactId);

        Assert.NotNull(
            result);

        var usage =
            Assert.Single(
                result!.AssessmentUses);

        Assert.Equal(
            assessment.Name,
            usage.AssessmentName);

        Assert.Equal(
            assessment.AssessmentType,
            usage.AssessmentType);

        Assert.Equal(
            assessment.Status,
            usage.AssessmentStatus);

        Assert.Equal(
            assessment.ArtifactDueDate,
            usage.ArtifactDueDate);

        Assert.Equal(
            assessmentUpdatedAtUtc,
            usage.LastActivityAtUtc);

        Assert.NotNull(
            result.RecentActivity);

        Assert.Equal(
            2,
            result.RecentActivity!.Count);

        Assert.Equal(
            "artifact.assessment.linked",
            result.RecentActivity[0]
                .EventType);

        Assert.Equal(
            assessmentId,
            result.RecentActivity[0]
                .AssessmentId);
    }

    [Fact]
    public async Task
        GetAsync_RecentActivity_IsTenantArtifactScopedAndLimitedToFive()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var otherOrganizationId =
            Guid.NewGuid();

        var artifact =
            new Artifact
            {
                Id =
                    Guid.NewGuid(),

                OwnerOrganizationId =
                    organizationId,

                OwnershipKind =
                    "Organization",

                AccessClassification =
                    "Standard",

                Name =
                    "System Configuration",

                ArtifactType =
                    "Configuration",

                CollectionMethod =
                    "Manual",

                SourceType =
                    "Manual",

                Status =
                    "Pending",

                MetadataJson =
                    "{}",

                ProvenanceJson =
                    "{}",

                CreatedAtUtc =
                    DateTime.UtcNow
                        .AddDays(
                            -1),

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Artifacts.Add(
            artifact);

        var baseTime =
            new DateTime(
                2026,
                9,
                5,
                12,
                0,
                0,
                DateTimeKind.Utc);

        for (
            var index = 0;
            index < 7;
            index++)
        {
            db.Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .Add(
                    new ArtifactEvidenceGovernanceAuditEvent
                    {
                        EventType =
                            $"artifact.test.{index}",

                        ArtifactId =
                            artifact.Id,

                        UserId =
                            Guid.NewGuid(),

                        ActorOrganizationId =
                            organizationId,

                        TargetOrganizationId =
                            organizationId,

                        AccessPath =
                            "DirectMember",

                        OccurredAtUtc =
                            baseTime.AddMinutes(
                                index)
                    });
        }

        db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        "artifact.test.other-tenant",

                    ArtifactId =
                        artifact.Id,

                    UserId =
                        Guid.NewGuid(),

                    ActorOrganizationId =
                        otherOrganizationId,

                    TargetOrganizationId =
                        otherOrganizationId,

                    AccessPath =
                        "DirectMember",

                    OccurredAtUtc =
                        baseTime.AddHours(
                            1)
                });

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var result =
            await service.GetAsync(
                organizationId,
                artifact.Id);

        Assert.NotNull(
            result);

        Assert.NotNull(
            result!.RecentActivity);

        Assert.Equal(
            5,
            result.RecentActivity!.Count);

        Assert.Equal(
            "artifact.test.6",
            result.RecentActivity[0]
                .EventType);

        Assert.Equal(
            "artifact.test.2",
            result.RecentActivity[4]
                .EventType);

        Assert.DoesNotContain(
            result.RecentActivity,
            activity =>
                activity.EventType ==
                "artifact.test.other-tenant");
    }

    [Fact]
    public void
        RecentActivityContract_DoesNotExposeTechnicalDetailsJson()
    {
        var property =
            typeof(
                OrganizationArtifactRecentActivityResult)
                .GetProperty(
                    "DetailsJson");

        Assert.Null(
            property);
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
}
