using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class TargetFriendlyNumberModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TargetFriendlyNumberSequence>(
            entity =>
            {
                entity.ToTable(
                    "target_friendly_number_sequences");

                entity.HasKey(
                    x => x.Prefix);

                entity.Property(
                        x => x.Prefix)
                    .HasMaxLength(8)
                    .IsRequired();

                entity.Property(
                        x => x.NextValue)
                    .IsRequired();

                entity.ToTable(
                    table =>
                        table.HasCheckConstraint(
                            "CK_target_friendly_number_sequence_positive",
                            "\"NextValue\" > 0"));
            });
    }
}