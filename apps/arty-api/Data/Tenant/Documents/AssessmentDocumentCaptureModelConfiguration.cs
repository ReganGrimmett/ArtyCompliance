using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Documents;

public static class
    AssessmentDocumentCaptureModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentDocumentCapture>(
            entity =>
            {
                entity.ToTable(
                    "assessment_document_captures");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Purpose)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SnapshotSha256Hash)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.Notes)
                    .HasMaxLength(2000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.Purpose,
                            x.CaptureNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.SnapshotSha256Hash);

                entity.HasIndex(
                    x => x.CreatedAtUtc);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            AssessmentDocumentCaptureItem>(
            entity =>
            {
                entity.ToTable(
                    "assessment_document_capture_items");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.BindingMode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.WorkflowState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.FileName)
                    .HasMaxLength(500);

                entity.Property(x => x.ContentType)
                    .HasMaxLength(200);

                entity.Property(x => x.FileSha256Hash)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(
                        x => x.ContentSchemaVersion)
                    .HasMaxLength(50);

                entity.Property(
                        x => x.ContentSha256Hash)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentDocumentCaptureId,
                            x.ManagedDocumentId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.ManagedDocumentVersionId);

                entity.HasIndex(
                    x =>
                        x.ManagedDocumentContentRevisionId);

                entity.HasOne<AssessmentDocumentCapture>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentDocumentCaptureId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocument>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocumentVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        ManagedDocumentContentRevision>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ManagedDocumentContentRevisionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}