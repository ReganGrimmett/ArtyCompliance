using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

/// <summary>
/// First-class, target-scoped classification lineage using existing history tables.
/// Unique event/review references enforce one publication per historical transition.
/// </summary>
public static class ComplianceOperationsClassificationLineageModelConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<ComplianceUserClassificationHistory>()
            .HasAlternateKey(value => new { value.TargetOrganizationId, value.Id });
        modelBuilder.Entity<ComplianceDeviceClassificationHistory>()
            .HasAlternateKey(value => new { value.TargetOrganizationId, value.Id });

        ConfigureReferences(
            modelBuilder.Entity<ComplianceNormalizedChange>(), "nc");
        ConfigureReferences(
            modelBuilder.Entity<ComplianceChangeReview>(), "cr");
    }

    private static void ConfigureReferences<TEntity>(
        EntityTypeBuilder<TEntity> entity,
        string indexPrefix)
        where TEntity : class
    {
        const string target = nameof(ComplianceNormalizedChange.TargetOrganizationId);
        const string user = nameof(ComplianceNormalizedChange.UserClassificationHistoryId);
        const string device = nameof(ComplianceNormalizedChange.DeviceClassificationHistoryId);

        entity.HasOne<ComplianceUserClassificationHistory>()
            .WithMany()
            .HasForeignKey(target, user)
            .HasPrincipalKey(
                nameof(ComplianceUserClassificationHistory.TargetOrganizationId),
                nameof(ComplianceUserClassificationHistory.Id))
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        entity.HasOne<ComplianceDeviceClassificationHistory>()
            .WithMany()
            .HasForeignKey(target, device)
            .HasPrincipalKey(
                nameof(ComplianceDeviceClassificationHistory.TargetOrganizationId),
                nameof(ComplianceDeviceClassificationHistory.Id))
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        entity.HasIndex(target, user)
            .IsUnique()
            .HasFilter("\"UserClassificationHistoryId\" IS NOT NULL")
            .HasDatabaseName($"UX_comp_{indexPrefix}_user_classification_history");

        entity.HasIndex(target, device)
            .IsUnique()
            .HasFilter("\"DeviceClassificationHistoryId\" IS NOT NULL")
            .HasDatabaseName($"UX_comp_{indexPrefix}_device_classification_history");
    }
}
