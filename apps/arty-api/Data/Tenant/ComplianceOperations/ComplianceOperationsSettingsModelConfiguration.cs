using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceOperationsSettingsModelConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceOperationsSettingsSection>(
            entity =>
            {
                entity.ToTable(
                    "compliance_operations_settings_sections",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_settings_schema_version",
                            "\"SchemaVersion\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_settings_version",
                            "\"Version\" > 0");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SectionKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.ConfigurationJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.SchemaVersion)
                    .IsRequired();

                entity.Property(x => x.Version)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.SectionKey
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_settings_target_section");

                entity.HasIndex(
                    x => x.UpdatedAtUtc);
            });

        modelBuilder.Entity<ComplianceOperationsSettingsAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "compliance_operations_settings_audit_events",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_settings_audit_version",
                            "\"Version\" > 0");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.SectionKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.EventType)
                    .HasMaxLength(120)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(x => x.BeforeJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.AfterJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.SectionKey,
                        x.OccurredAtUtc
                    })
                    .HasDatabaseName(
                        "IX_compliance_settings_audit_target_section_time");

                entity.HasIndex(x => x.UserId);

                entity.HasIndex(x => x.ActorOrganizationId);

                entity.HasIndex(x => x.AccessGrantId);
            });

        modelBuilder.Entity<ComplianceOperationsSettingsChangedEvent>(
            entity =>
            {
                entity.ToTable(
                    "compliance_operations_settings_changed_events",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_settings_changed_event_schema",
                            "\"EventSchemaVersion\" > 0");

                        table.HasCheckConstraint(
                            "CK_compliance_settings_changed_settings_version",
                            "\"SettingsVersion\" > 0");
                    });

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventName)
                    .HasMaxLength(120)
                    .IsRequired();

                entity.Property(x => x.SectionKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.ChangeKind)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(x => x.BeforeJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.AfterJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.SectionKey,
                            x.SettingsVersion
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_settings_changed_target_section_version");

                entity.HasIndex(x => x.OccurredAtUtc)
                    .HasDatabaseName(
                        "IX_compliance_settings_changed_occurred");

                entity.HasIndex(x => x.ActorOrganizationId);

                entity.HasIndex(x => x.UserId);

                entity.HasIndex(x => x.AccessGrantId);
            });
    }
}