using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Findings;

public static class FindingModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentFinding>(
            entity =>
            {
                entity.ToTable(
                    "assessment_findings",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_assessment_findings_scope",
                            "\"AssessmentFrameworkNodeId\" IS NULL OR \"AssessmentId\" IS NOT NULL");

                        table.HasCheckConstraint(
                            "CK_assessment_findings_assignment",
                            "(\"AssignedPrincipalKind\" IS NULL AND \"AssignedPrincipalOrganizationId\" IS NULL AND \"AssignedPrincipalId\" IS NULL) OR (\"AssignedPrincipalKind\" IN ('User','Role') AND \"AssignedPrincipalOrganizationId\" IS NOT NULL AND \"AssignedPrincipalId\" IS NOT NULL)");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ReferenceCode)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.FindingTypeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Statement)
                    .HasMaxLength(8000)
                    .IsRequired();

                entity.Property(x => x.Impact)
                    .HasMaxLength(4000);

                entity.Property(x => x.Recommendation)
                    .HasMaxLength(4000);

                entity.Property(x => x.SeverityKey)
                    .HasMaxLength(100);

                entity.Property(x => x.LifecycleState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.DeterminationSnapshot)
                    .HasMaxLength(100);

                entity.Property(x => x.SourceType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SourceReference)
                    .HasMaxLength(500);

                entity.Property(
                        x => x.AssignedPrincipalKind)
                    .HasMaxLength(50);

                entity.HasIndex(
                        x => new
                        {
                            x.AssignedPrincipalOrganizationId,
                            x.AssignedPrincipalId
                        })
                    .HasDatabaseName(
                        "IX_assessment_findings_assigned_principal");

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => x.ReferenceCode)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_target_finding_reference");

                entity.HasIndex(
                    x => x.AssessmentFrameworkNodeId);

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.LifecycleState,
                        x.IsArchived
                    });

                entity.HasIndex(
                    x => x.FindingTypeKey);

                entity.HasIndex(
                    x => x.SeverityKey);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentFrameworkNodeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentFindingLink>(
            entity =>
            {
                entity.ToTable(
                    "assessment_finding_links");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.LinkType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.TargetStableKey)
                    .HasMaxLength(250);

                entity.Property(x => x.RelationshipType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Notes)
                    .HasMaxLength(2000);

                entity.HasIndex(x => x.FindingId);

                entity.HasIndex(
                    x => new
                    {
                        x.LinkType,
                        x.TargetId
                    });

                entity.HasIndex(x => x.TargetVersionId);

                /*
                 * Automatic canonical Device links use one link per
                 * Finding+Device. Existing human link semantics remain
                 * unchanged for all other LinkType values.
                 */
                entity.HasIndex(
                        x => new
                        {
                            x.FindingId,
                            x.LinkType,
                            x.TargetId
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_finding_link_device_target")
                    .HasFilter(
                        "\"LinkType\" = 'ComplianceDevice'");

                entity.HasOne<AssessmentFinding>()
                    .WithMany()
                    .HasForeignKey(x => x.FindingId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentFindingHistory>(
            entity =>
            {
                entity.ToTable(
                    "assessment_finding_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.FromState)
                    .HasMaxLength(50);

                entity.Property(x => x.ToState)
                    .HasMaxLength(50);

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

                entity.HasIndex(x => x.FindingId);

                entity.HasIndex(x => x.ActorUserId);

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasOne<AssessmentFinding>()
                    .WithMany()
                    .HasForeignKey(x => x.FindingId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}