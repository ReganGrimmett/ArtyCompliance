using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Productivity;

public static class
    Step180ProductivityModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantSavedView>(
            entity =>
            {
                entity.ToTable(
                    "tenant_saved_views");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ScopeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.ModuleKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.FilterJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.SortJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.UserId,
                            x.ScopeKey,
                            x.ModuleKey,
                            x.Name
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.UserId,
                        x.ScopeKey,
                        x.IsDefault
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TenantPinnedItem>(
            entity =>
            {
                entity.ToTable(
                    "tenant_pinned_items");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ScopeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.ReferenceKey)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.ItemType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.DisplayLabelSnapshot)
                    .HasMaxLength(500);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.UserId,
                            x.ScopeKey,
                            x.ReferenceKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.ItemType,
                        x.ItemId,
                        x.ItemVersionId
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TenantRecentItem>(
            entity =>
            {
                entity.ToTable(
                    "tenant_recent_items");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ScopeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.ReferenceKey)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.ItemType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.DisplayLabelSnapshot)
                    .HasMaxLength(500);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.UserId,
                            x.ScopeKey,
                            x.ReferenceKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.UserId,
                        x.ScopeKey,
                        x.LastAccessedAtUtc
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TenantNotification>(
            entity =>
            {
                entity.ToTable(
                    "tenant_notifications");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ScopeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.KindKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SeverityKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Body)
                    .HasMaxLength(4000)
                    .IsRequired();

                entity.Property(x => x.SourceType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SourceStableKey)
                    .HasMaxLength(300);

                entity.Property(x => x.DedupeKey)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.RecipientUserId,
                            x.DedupeKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.RecipientUserId,
                        x.ScopeKey,
                        x.ReadAtUtc,
                        x.DismissedAtUtc,
                        x.WithdrawnAtUtc
                    });

                entity.HasIndex(x => x.AssessmentId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TenantReportExport>(
            entity =>
            {
                entity.ToTable(
                    "tenant_report_exports");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ReportKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Format)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ParametersJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ContentSha256)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.FileName)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.MediaType)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.GeneratedAtUtc
                    });

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.ContentSha256);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}