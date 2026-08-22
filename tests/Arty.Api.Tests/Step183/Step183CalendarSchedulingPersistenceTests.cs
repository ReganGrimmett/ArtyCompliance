using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step183;

public sealed class Step183CalendarSchedulingPersistenceTests
{
    [Fact]
    public void Scheduling_settings_are_in_tenant_model()
    {
        using var db =
            CreateDb();

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(
                    CalendarSchedulingSettings)));
    }

    [Fact]
    public void Scheduling_settings_are_unique_per_target()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    CalendarSchedulingSettings))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            "TargetOrganizationId"
                        }));
    }

    [Fact]
    public void Scheduling_audit_is_in_tenant_model()
    {
        using var db =
            CreateDb();

        Assert.NotNull(
            db.Model.FindEntityType(
                typeof(
                    CalendarSchedulingAuditEvent)));
    }

    [Fact]
    public void Canonical_assessment_schedule_has_unique_identity_index()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ComplianceCalendarItem))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(x => x.Name)
                    .SequenceEqual(
                        new[]
                        {
                            "SourceType",
                            "SourceStableKey"
                        }));
    }

    [Fact]
    public async Task Scheduling_audit_history_is_immutable()
    {
        await using var db =
            CreateDb();

        var value =
            new CalendarSchedulingAuditEvent
            {
                EntityType =
                    "AssessmentSchedule",

                EntityId =
                    Guid.NewGuid(),

                Action =
                    "Created",

                ActorUserId =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    Guid.NewGuid(),

                AccessPath =
                    "DirectMember"
            };

        db.Set<CalendarSchedulingAuditEvent>()
            .Add(value);

        await db.SaveChangesAsync();

        value.Action =
            "Mutated";

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () => db.SaveChangesAsync());
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step183-persistence-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }
}