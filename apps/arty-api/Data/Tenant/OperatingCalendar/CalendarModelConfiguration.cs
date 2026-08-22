using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.OperatingCalendar;

public static class CalendarModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceCalendarItem>(
            entity =>
            {
                entity.ToTable(
                    "compliance_calendar_items");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(8000);

                entity.Property(x => x.KindKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.PriorityKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SourceType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SourceStableKey)
                    .HasMaxLength(300);

                entity.Property(x => x.TimeZoneId)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.RecurrenceRule)
                    .HasMaxLength(2000);

                entity.Property(x => x.OwnerRoleKey)
                    .HasMaxLength(200);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.StartAtUtc);

                entity.HasIndex(x => x.DueAtUtc);

                entity.HasIndex(
                    x => new
                    {
                        x.Status,
                        x.IsArchived,
                        x.DueAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.SourceType,
                        x.SourceId,
                        x.SourceVersionId
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.KindKey,
                        x.IsArchived
                    });

                /*
                 * One durable canonical Assessment schedule.
                 * Legacy/noncanonical Assessment-source rows
                 * without the stable key do not participate.
                 */
                entity.HasIndex(
                        x => new
                        {
                            x.SourceType,
                            x.SourceStableKey
                        })
                    .IsUnique()
                    .HasFilter(
                        "\"SourceType\" = 'Assessment' AND \"SourceStableKey\" IS NOT NULL")
                    .HasDatabaseName(
                        "UX_compliance_calendar_assessment_source");

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceCalendarReminder>(
            entity =>
            {
                entity.ToTable(
                    "compliance_calendar_reminders");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ChannelKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.CalendarItemId);

                entity.HasIndex(
                        x => new
                        {
                            x.CalendarItemId,
                            x.OffsetMinutes,
                            x.ChannelKey,
                            x.RecipientUserId
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_calendar_reminder");

                entity.HasOne<ComplianceCalendarItem>()
                    .WithMany()
                    .HasForeignKey(x => x.CalendarItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceCalendarHistory>(
            entity =>
            {
                entity.ToTable(
                    "compliance_calendar_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();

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

                entity.HasIndex(x => x.CalendarItemId);

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasOne<ComplianceCalendarItem>()
                    .WithMany()
                    .HasForeignKey(x => x.CalendarItemId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<CalendarSchedulingSettings>(
            entity =>
            {
                entity.ToTable(
                    "calendar_scheduling_settings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.TimeZoneId)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.TargetOrganizationId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_calendar_scheduling_settings_target");
            });

        modelBuilder.Entity<CalendarSchedulingAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "calendar_scheduling_audit_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EntityType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Action)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.DetailJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.CalendarItemId);

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasIndex(
                    x => new
                    {
                        x.EntityType,
                        x.EntityId,
                        x.CreatedAtUtc
                    });
            });
    }
}