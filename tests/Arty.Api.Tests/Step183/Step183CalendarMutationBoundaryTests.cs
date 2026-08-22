namespace Arty.Api.Tests.Step183;

public sealed class Step183CalendarMutationBoundaryTests
{
    [Fact]
    public void Generic_calendar_cannot_create_assessment_schedule()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "OperatingCalendar",
                "CalendarTenantService.cs");

        Assert.Contains(
            "Assessment schedules must be created through the dedicated scheduling API.",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Generic_calendar_mutation_boundary_covers_all_mutators()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "OperatingCalendar",
                "CalendarTenantService.cs");

        Assert.Equal(
            3,
            Count(
                source,
                "Assessment schedules must be changed through the dedicated scheduling API."));
    }

    [Fact]
    public void Work_management_invokes_schedule_conflict_enforcement()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "WorkManagement",
                "WorkManagementTenantService.cs");

        Assert.Contains(
            "FindAssignmentConflictsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AllowScheduleConflictOverride",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Resource_conflict_override_requires_calendar_manage()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "WorkManagement",
                "WorkManagementTenantService.cs");

        Assert.Contains(
            "ArtyPermissions.Calendar.Manage",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResourceAssignedWithConflictOverride",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Assessment_date_is_documented_as_projection_only()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "OperatingCalendar",
                "AssessmentSchedulingTenantService.cs");

        Assert.Contains(
            "Compatibility/query projection only.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceCalendarItem remains authoritative.",
            source,
            StringComparison.Ordinal);
    }

    private static int Count(
        string value,
        string token) =>
        (
            value.Length -
            value.Replace(
                token,
                string.Empty,
                StringComparison.Ordinal).Length
        ) /
        token.Length;

    private static string ReadSource(
        params string[] segments)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(segments)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}