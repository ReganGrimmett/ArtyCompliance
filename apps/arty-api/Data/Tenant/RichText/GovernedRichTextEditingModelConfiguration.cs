using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.RichText;

internal static class
    GovernedRichTextEditingModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            GovernedRichTextEditLease>(
            entity =>
            {
                entity.ToTable(
                    "governed_rich_text_edit_leases",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_governed_rich_text_edit_lease_expiration",
                            "\"LeaseExpiresAtUtc\" > \"LastHeartbeatAtUtc\"");
                    });

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.ResourceType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.Designation)
                    .HasMaxLength(100);

                entity.Property(
                        value =>
                            value.ClientInstanceId)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.ReleaseReason)
                    .HasMaxLength(50);

                entity.Property(
                        value =>
                            value.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                /*
                 * One canonical operational lease row per
                 * governed rich-text resource.
                 */
                entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.ResourceType,
                                value.ResourceId
                            })
                    .IsUnique();

                entity.HasIndex(
                        value =>
                            value.LeaseToken)
                    .IsUnique();

                entity.HasIndex(
                    value =>
                        value.AssessmentId);

                entity.HasIndex(
                    value =>
                        value.HolderUserId);

                entity.HasIndex(
                    value =>
                        value.LeaseExpiresAtUtc);
            });

        modelBuilder.Entity<
            GovernedRichTextEditLeaseAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "governed_rich_text_edit_lease_audit_events");

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.ResourceType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.EventType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.Designation)
                    .HasMaxLength(100);

                entity.Property(
                        value =>
                            value.ClientInstanceId)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.DetailsJson)
                    .HasColumnType(
                        "jsonb")
                    .HasDefaultValue(
                        "{}")
                    .IsRequired();

                entity.HasIndex(
                    value =>
                        value.TargetOrganizationId);

                entity.HasIndex(
                    value =>
                        value.AssessmentId);

                entity.HasIndex(
                    value =>
                        value.ResourceId);

                entity.HasIndex(
                    value =>
                        value.LeaseToken);

                entity.HasIndex(
                    value =>
                        value.UserId);

                entity.HasIndex(
                    value =>
                        value.OccurredAtUtc);
            });
    }
}
