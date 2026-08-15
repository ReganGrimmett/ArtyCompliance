using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Poam;

public static class PoamModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentPoamPlan>(
            entity =>
            {
                entity.ToTable(
                    "assessment_poam_plans");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.PlanKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.PurposeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ComplianceLevelKey)
                    .HasMaxLength(100);

                entity.Property(x => x.AssessmentTrackKey)
                    .HasMaxLength(100);

                entity.Property(x => x.PolicyProfile)
                    .HasMaxLength(150);

                entity.Property(x => x.PolicySnapshotJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.PlanKey
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_poam_plan_key");

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.PurposeKey,
                        x.Status
                    });

                entity.HasIndex(x => x.CloseoutDueAtUtc);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentPoamItem>(
            entity =>
            {
                entity.ToTable(
                    "assessment_poam_items");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RequirementStableKey)
                    .HasMaxLength(200);

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Deficiency)
                    .HasMaxLength(8000)
                    .IsRequired();

                entity.Property(x => x.RemediationPlan)
                    .HasMaxLength(8000)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.EligibilityState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.EligibilityReasonCode)
                    .HasMaxLength(150);

                entity.Property(x => x.EligibilitySnapshotJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.ResponsibleParty)
                    .HasMaxLength(500);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.PlanId);

                entity.HasIndex(x => x.FindingId);

                entity.HasIndex(x => x.AssessmentFrameworkNodeId);

                entity.HasIndex(
                    x => new
                    {
                        x.PlanId,
                        x.RequirementStableKey
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.PlanId,
                        x.Status,
                        x.IsArchived
                    });

                entity.HasIndex(x => x.TargetCompletionDateUtc);

                entity.HasOne<AssessmentPoamPlan>()
                    .WithMany()
                    .HasForeignKey(x => x.PlanId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<AssessmentFinding>()
                    .WithMany()
                    .HasForeignKey(x => x.FindingId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentFrameworkNodeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentPoamMilestone>(
            entity =>
            {
                entity.ToTable(
                    "assessment_poam_milestones");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.PoamItemId,
                            x.Sequence
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_poam_milestone_sequence");

                entity.HasIndex(x => x.DueAtUtc);

                entity.HasOne<AssessmentPoamItem>()
                    .WithMany()
                    .HasForeignKey(x => x.PoamItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentPoamHistory>(
            entity =>
            {
                entity.ToTable(
                    "assessment_poam_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EntityType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.DetailJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(x => x.PlanId);

                entity.HasIndex(
                    x => new
                    {
                        x.EntityType,
                        x.EntityId
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasOne<AssessmentPoamPlan>()
                    .WithMany()
                    .HasForeignKey(x => x.PlanId)
                    .OnDelete(DeleteBehavior.Restrict);
            });        modelBuilder.Entity<AssessmentPoamEvidenceLink>(            entity =>            {                entity.ToTable(                    "assessment_poam_evidence_links");                entity.HasKey(x => x.Id);                entity.Property(x => x.LinkType)                    .HasMaxLength(100)                    .IsRequired();                entity.Property(x => x.TargetStableKey)                    .HasMaxLength(300);                entity.Property(x => x.Notes)                    .HasMaxLength(4000);                entity.Property(x => x.RevocationReason)                    .HasMaxLength(2000);                entity.HasIndex(x => x.PlanId);                entity.HasIndex(x => x.PoamItemId);                entity.HasIndex(x => x.MilestoneId);                entity.HasIndex(                    x => new                    {                        x.LinkType,                        x.TargetId,                        x.TargetVersionId                    });                entity.HasIndex(                    x => new                    {                        x.PlanId,                        x.IsRevoked                    });                entity.HasOne<AssessmentPoamPlan>()                    .WithMany()                    .HasForeignKey(x => x.PlanId)                    .OnDelete(DeleteBehavior.Restrict);                entity.HasOne<AssessmentPoamItem>()                    .WithMany()                    .HasForeignKey(x => x.PoamItemId)                    .OnDelete(DeleteBehavior.Restrict);                entity.HasOne<AssessmentPoamMilestone>()                    .WithMany()                    .HasForeignKey(x => x.MilestoneId)                    .OnDelete(DeleteBehavior.Restrict);            });        modelBuilder.Entity<AssessmentPoamCloseoutAssessment>(            entity =>            {                entity.ToTable(                    "assessment_poam_closeout_assessments");                entity.HasKey(x => x.Id);                entity.Property(x => x.AssessmentTrackKey)                    .HasMaxLength(100)                    .IsRequired();                entity.Property(x => x.AuthorityKind)                    .HasMaxLength(100)                    .IsRequired();                entity.Property(x => x.Outcome)                    .HasMaxLength(50)                    .IsRequired();                entity.Property(x => x.Notes)                    .HasMaxLength(4000);                entity.Property(x => x.SnapshotJson)                    .HasColumnType("jsonb")                    .IsRequired();                entity.HasIndex(                        x => new                        {                            x.PlanId,                            x.AttemptNumber                        })                    .IsUnique()                    .HasDatabaseName(                        "UX_assessment_poam_closeout_attempt");                entity.HasIndex(                    x => new                    {                        x.PlanId,                        x.PerformedAtUtc                    });                entity.HasOne<AssessmentPoamPlan>()                    .WithMany()                    .HasForeignKey(x => x.PlanId)                    .OnDelete(DeleteBehavior.Restrict);            });        modelBuilder.Entity<AssessmentPoamCloseoutItemResult>(            entity =>            {                entity.ToTable(                    "assessment_poam_closeout_item_results");                entity.HasKey(x => x.Id);                entity.Property(                        x => x.RequirementStableKeySnapshot)                    .HasMaxLength(200);                entity.Property(                        x => x.DeterminationSnapshot)                    .HasMaxLength(50)                    .IsRequired();                entity.HasIndex(                        x => new                        {                            x.CloseoutAssessmentId,                            x.PoamItemId                        })                    .IsUnique()                    .HasDatabaseName(                        "UX_assessment_poam_closeout_item");                entity.HasIndex(                    x => x.AssessmentFrameworkNodeId);                entity.HasOne<AssessmentPoamCloseoutAssessment>()                    .WithMany()                    .HasForeignKey(                        x => x.CloseoutAssessmentId)                    .OnDelete(DeleteBehavior.Restrict);                entity.HasOne<AssessmentPoamItem>()                    .WithMany()                    .HasForeignKey(x => x.PoamItemId)                    .OnDelete(DeleteBehavior.Restrict);                entity.HasOne<AssessmentFrameworkNode>()                    .WithMany()                    .HasForeignKey(                        x => x.AssessmentFrameworkNodeId)                    .OnDelete(DeleteBehavior.Restrict);            });    }}