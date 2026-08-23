namespace Arty.Api.Data.Entities;

public sealed class UserPreference
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid UserId { get; set; }

    public string Theme { get; set; } =
        "system";

    public string DashboardLayout { get; set; } =
        "default";

    public string TablePreferencesJson { get; set; } =
        "{}";

    public string SavedViewsJson { get; set; } =
        "{}";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}
