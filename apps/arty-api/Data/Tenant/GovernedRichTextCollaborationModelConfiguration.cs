using Arty.Api.Data.Tenant.Entities;
using Arty.Application.RichText;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class
    GovernedRichTextCollaborationModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            GovernedRichTextCommentThread>(
            entity =>
            {
                entity.ToTable(
                    "governed_rich_text_comment_threads");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.ResourceType)
                    .HasMaxLength(
                        GovernedRichTextCollaborationLimits
                            .MaximumResourceTypeLength)
                    .IsRequired();

                entity.Property(
                        x => x.FieldKey)
                    .HasMaxLength(
                        GovernedRichTextCollaborationLimits
                            .MaximumFieldKeyLength)
                    .IsRequired();

                entity.Property(
                        x => x.AnchorTextSnapshot)
                    .HasMaxLength(
                        GovernedRichTextCollaborationLimits
                            .MaximumAnchorTextSnapshotLength);

                entity.Property(
                        x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.ResourceType,
                        x.ResourceId,
                        x.AssessmentId,
                        x.FieldKey,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.Status,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(
                    x => x.AccessGrantId);
            });

        modelBuilder.Entity<
            GovernedRichTextComment>(
            entity =>
            {
                entity.ToTable(
                    "governed_rich_text_comments");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.Body)
                    .HasMaxLength(
                        GovernedRichTextCollaborationLimits
                            .MaximumCommentBodyLength)
                    .IsRequired();

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.ThreadId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(
                    x => x.AccessGrantId);

                entity.HasOne(
                        x => x.Thread)
                    .WithMany(
                        x => x.Comments)
                    .HasForeignKey(
                        x => x.ThreadId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            GovernedRichTextCommentAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "governed_rich_text_comment_audit_events");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.ResourceType)
                    .HasMaxLength(
                        GovernedRichTextCollaborationLimits
                            .MaximumResourceTypeLength)
                    .IsRequired();

                entity.Property(
                        x => x.FieldKey)
                    .HasMaxLength(
                        GovernedRichTextCollaborationLimits
                            .MaximumFieldKeyLength)
                    .IsRequired();

                entity.Property(
                        x => x.EventType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(
                        x => x.MetadataJson)
                    .HasMaxLength(
                        GovernedRichTextCollaborationLimits
                            .MaximumAuditMetadataLength)
                    .IsRequired();

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.ResourceType,
                        x.ResourceId,
                        x.AssessmentId,
                        x.FieldKey,
                        x.OccurredAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.ThreadId,
                        x.OccurredAtUtc
                    });

                entity.HasIndex(
                    x => x.AccessGrantId);

                entity.HasOne(
                        x => x.Thread)
                    .WithMany(
                        x => x.AuditEvents)
                    .HasForeignKey(
                        x => x.ThreadId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}
