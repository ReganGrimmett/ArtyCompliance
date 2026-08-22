using Arty.Api.Data.Tenant.OperatingCalendar.ExternalSync;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Arty.Api.Data.Tenant.OperatingCalendar.ExternalSync;

public sealed class CalendarExternalSynchronizationConfiguration :
    IEntityTypeConfiguration<CalendarExternalSynchronization>
{
    public void Configure(
        EntityTypeBuilder<CalendarExternalSynchronization> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExternalCalendarItemId)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.SyncFingerprint)
            .HasMaxLength(500)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.ComplianceCalendarItemId,
            x.ProviderType
        });
    }
}

public sealed class CalendarSynchronizationHistoryConfiguration :
    IEntityTypeConfiguration<CalendarSynchronizationHistory>
{
    public void Configure(
        EntityTypeBuilder<CalendarSynchronizationHistory> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.AccessPath)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(x => x.CalendarExternalSynchronizationId);
    }
}