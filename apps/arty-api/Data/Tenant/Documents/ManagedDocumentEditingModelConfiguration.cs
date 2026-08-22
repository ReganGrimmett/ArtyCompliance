using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Documents;

public static class
    ManagedDocumentEditingModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ManagedDocument>(
            entity =>
            {
                entity.Property(
                        x =>
                            x.NextContentRevisionNumber)
                    .HasDefaultValue(1)
                    .IsRequired();

                entity.HasIndex(
                    x => x.CurrentContentRevisionId);

                entity.HasIndex(
                    x => x.ReviewDocumentVersionId);

                entity.HasIndex(
                    x => x.ReviewContentRevisionId);

                entity.HasIndex(
                    x => x.FinalizedDocumentVersionId);

                entity.HasIndex(
                    x => x.FinalizedContentRevisionId);
            });

        modelBuilder.Entity<ManagedDocumentEditLease>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_edit_leases");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ReleaseReason)
                    .HasMaxLength(100);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.LeaseToken)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.ManagedDocumentId,
                        x.ReleasedAtUtc,
                        x.ExpiresAtUtc
                    });

                /*
                 * Only one unreleased editor lease may exist
                 * for a document at a time. Expired leases are
                 * explicitly released before replacement.
                 */
                entity.HasIndex(
                        x => x.ManagedDocumentId)
                    .IsUnique()
                    .HasFilter(
                        "\"ReleasedAtUtc\" IS NULL")
                    .HasDatabaseName(
                        "UX_managed_document_active_edit_lease");

                entity.HasOne<ManagedDocument>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ManagedDocumentContentRevision>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_content_revisions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ContentFormat)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        x => x.ContentSchemaVersion)
                    .HasMaxLength(50)
                    .IsRequired();

                /*
                 * Store canonical JSON as exact text.
                 * The exact canonical bytes are what the
                 * SHA-256 fingerprint represents.
                 */
                entity.Property(x => x.ContentJson)
                    .HasColumnType("text")
                    .IsRequired();

                entity.Property(x => x.ContentSha256Hash)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.ChangeSummary)
                    .HasMaxLength(1000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ManagedDocumentId,
                            x.RevisionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.ManagedDocumentId,
                            x.ClientSaveId
                        })
                    .IsUnique();

                entity.HasIndex(x => x.ParentRevisionId);

                entity.HasIndex(x => x.EditLeaseId);

                entity.HasIndex(x => x.CreatedAtUtc);

                entity.HasOne<ManagedDocument>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocumentContentRevision>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ParentRevisionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocumentEditLease>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.EditLeaseId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}