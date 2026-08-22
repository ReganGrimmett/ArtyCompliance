using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Integrations.SharePoint;

public sealed class ManagedDocumentExternalImport
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ManagedDocumentId { get; set; }

    public Guid ManagedDocumentVersionId { get; set; }

    public Guid IdempotencyKey { get; set; }

    public Guid ConnectionId { get; set; }

    public Guid ConnectionVersionId { get; set; }

    public string SourceSiteId { get; set; } =
        string.Empty;

    public string SourceDriveId { get; set; } =
        string.Empty;

    public string SourceItemId { get; set; } =
        string.Empty;

    public string SourceETag { get; set; } =
        string.Empty;

    public DateTime? SourceLastModifiedAtUtc
    {
        get;
        set;
    }

    public string SourceFileName { get; set; } =
        string.Empty;

    public string ImportedFileName { get; set; } =
        string.Empty;

    public string ContentType { get; set; } =
        string.Empty;

    public long FileSizeBytes { get; set; }

    public string SourceFingerprint { get; set; } =
        string.Empty;

    public string ImportedSha256 { get; set; } =
        string.Empty;

    /*
     * Internal physical-storage identity.
     * Never expose this field through a public API contract.
     */
    public string StorageObjectKey { get; set; } =
        string.Empty;

    public int VersionNumber { get; set; }

    public string SecurityState { get; set; } =
        string.Empty;

    public Guid? ImportedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime ImportedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public static class Step180SharePointImportModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            ManagedDocumentExternalImport>(
            entity =>
            {
                entity.ToTable(
                    "managed_document_external_imports");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SourceSiteId)
                    .HasMaxLength(512)
                    .IsRequired();

                entity.Property(x => x.SourceDriveId)
                    .HasMaxLength(512)
                    .IsRequired();

                entity.Property(x => x.SourceItemId)
                    .HasMaxLength(512)
                    .IsRequired();

                entity.Property(x => x.SourceETag)
                    .HasMaxLength(1024)
                    .IsRequired();

                entity.Property(x => x.SourceFileName)
                    .HasMaxLength(512)
                    .IsRequired();

                entity.Property(x => x.ImportedFileName)
                    .HasMaxLength(512)
                    .IsRequired();

                entity.Property(x => x.ContentType)
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(x => x.SourceFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.ImportedSha256)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.StorageObjectKey)
                    .HasMaxLength(1024)
                    .IsRequired();

                entity.Property(x => x.SecurityState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.ManagedDocumentId,
                            x.IdempotencyKey
                        })
                    .IsUnique();

                entity.HasIndex(
                        x =>
                            x.ManagedDocumentVersionId)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.ConnectionVersionId,
                        x.SourceDriveId,
                        x.SourceItemId
                    });

                entity.HasIndex(
                    x => x.ImportedAtUtc);

                entity.HasOne<ManagedDocument>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ManagedDocumentVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ManagedDocumentVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtimationConnectionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => new
                        {
                            x.ConnectionVersionId,
                            x.ConnectionId
                        })
                    .HasPrincipalKey(
                        x => new
                        {
                            x.Id,
                            x.ArtimationConnectionId
                        })
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}