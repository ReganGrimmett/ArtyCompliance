using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.OperatingCalendar;

public sealed class CalendarWorkspaceProjectionTests
{
    private sealed class Context(ActiveSecurityContext current) : ICurrentSecurityContext
    { public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken token = default) => Task.FromResult<ActiveSecurityContext?>(current); }
    private static ActiveSecurityContext Current(Guid target, bool assessment = true) => new(Guid.NewGuid(), target, target,
        null, AccessPath.DirectMember, null, null, new HashSet<string>(assessment ? new[] { ArtyPermissions.Calendar.View, ArtyPermissions.Assessment.View } : new[] { ArtyPermissions.Calendar.View }));
    private static TenantDbContext Open() => new(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    [Fact]
    public async Task RealPersistedRowsPageChronologicallyWithExclusiveEndAndNoPrivateContent()
    {
        await using var db = Open(); var target = Guid.NewGuid(); var from = new DateTime(2026, 10, 4, 0, 0, 0, DateTimeKind.Utc);
        db.AddRange(new ComplianceCalendarItem { Title = "First", StartAtUtc = from, Description = "private narrative" },
            new ComplianceCalendarItem { Title = "Second", DueAtUtc = from.AddHours(1) },
            new ComplianceCalendarItem { Title = "Outside", DueAtUtc = from.AddDays(1) },
            new ComplianceCalendarItem { Title = "Archived", DueAtUtc = from, IsArchived = true });
        await db.SaveChangesAsync(); db.ChangeTracker.Clear(); var service = new CalendarTenantService(new Context(Current(target)));
        var first = await service.ListWorkspaceAsync(db, target, from, from.AddDays(1), take: 1);
        var second = await service.ListWorkspaceAsync(db, target, from, from.AddDays(1), skip: 1, take: 1);
        Assert.Equal(2, first.Total); Assert.Equal("First", Assert.Single(first.Items).Title);
        Assert.Equal("Second", Assert.Single(second.Items).Title); Assert.DoesNotContain("private narrative", System.Text.Json.JsonSerializer.Serialize(first));
        Assert.False(db.ChangeTracker.HasChanges());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CurrentAssessmentVisibilityFiltersBeforeTotalsAndPaging(bool scoped)
    {
        await using var db = Open(); var target = Guid.NewGuid(); var current = Current(target, scoped); var assessment = Guid.NewGuid();
        if (scoped) current = current with { AssessmentId = assessment };
        var from = new DateTime(2026, 10, 4, 0, 0, 0, DateTimeKind.Utc);
        db.AddRange(new ComplianceCalendarItem { Title = "Organization", DueAtUtc = from },
            new ComplianceCalendarItem { Title = "Assessment", DueAtUtc = from, AssessmentId = assessment },
            new ComplianceCalendarItem { Title = "Foreign assessment", DueAtUtc = from, AssessmentId = Guid.NewGuid() });
        await db.SaveChangesAsync(); var page = await new CalendarTenantService(new Context(current)).ListWorkspaceAsync(db, target, from, from.AddDays(1));
        Assert.Equal(1, page.Total); Assert.Equal(scoped ? "Assessment" : "Organization", Assert.Single(page.Items).Title);
    }
    [Theory]
    [InlineData("target")]
    [InlineData("permission")]
    [InlineData("range")]
    [InlineData("take")]
    public async Task InvalidAuthorityOrPageFailsClosed(string invalid)
    {
        await using var db = Open(); var target = Guid.NewGuid(); var current = Current(target);
        if (invalid == "permission") current = current with { Permissions = new HashSet<string>() };
        var from = new DateTime(2026, 10, 4, 0, 0, 0, DateTimeKind.Utc);
        var error = await Assert.ThrowsAsync<CalendarTenantException>(() => new CalendarTenantService(new Context(current)).ListWorkspaceAsync(db,
            invalid == "target" ? Guid.NewGuid() : target, from, from.AddDays(invalid == "range" ? 91 : 1), take: invalid == "take" ? 101 : 25));
        Assert.Equal(invalid is "target" or "permission" ? 403 : 400, error.StatusCode);
    }
}
