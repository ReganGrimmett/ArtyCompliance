namespace Arty.Api.Data.Entities;

public sealed class ArtimationRunnerRegistration
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid RunnerInstanceId { get; set; }

    public string RunnerType { get; set; } =
        string.Empty;

    public string ScopeType { get; set; } =
        string.Empty;

    public Guid? ScopeOrganizationId
    {
        get;
        set;
    }

    public string AllowedCloudEnvironmentsJson
    {
        get;
        set;
    } = "[]";

    public string ApplicationVersion { get; set; } =
        string.Empty;

    public string BuildSha256 { get; set; } =
        string.Empty;

    public int ProtocolVersion { get; set; }

    public int MaxConcurrentJobs { get; set; } = 1;

    public bool IsEnabled { get; set; } =
        true;

    public DateTime RegisteredAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastHeartbeatAtUtc
    {
        get;
        set;
    } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}