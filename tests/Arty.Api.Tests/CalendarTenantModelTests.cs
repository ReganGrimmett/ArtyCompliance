using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.OperatingCalendar;

public sealed class CalendarTenantModelTests
{
    [Fact]
    public void CalendarItem_TracksAssessmentSourceAndConcurrency()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(ComplianceCalendarItem))!;

        Assert.NotNull(
            entity.FindProperty(
                nameof(
                    ComplianceCalendarItem
                        .AssessmentId)));

        Assert.True(
            entity.FindProperty(
                nameof(
                    ComplianceCalendarItem
                        .ConcurrencyToken))!
                .IsConcurrencyToken);
    }

    [Fact]
    public void ReminderDefinition_IsUnique()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(ComplianceCalendarReminder))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ComplianceCalendarReminder
                                    .CalendarItemId),

                            nameof(
                                ComplianceCalendarReminder
                                    .OffsetMinutes),

                            nameof(
                                ComplianceCalendarReminder
                                    .ChannelKey),

                            nameof(
                                ComplianceCalendarReminder
                                    .RecipientUserId)
                        }));
    }

    [Fact]
    public void History_IsBoundToCalendarItem()
    {
        using var db =
            CreateDbContext();

        var entity =
            db.Model.FindEntityType(
                typeof(ComplianceCalendarHistory))!;

        Assert.Contains(
            entity.GetForeignKeys(),
            key =>
                key.Properties.Any(
                    property =>
                        property.Name ==
                        nameof(
                            ComplianceCalendarHistory
                                .CalendarItemId)));
    }

    private static TenantDbContext
        CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}