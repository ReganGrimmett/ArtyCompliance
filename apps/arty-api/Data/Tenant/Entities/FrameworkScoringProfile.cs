namespace Arty.Api.Data.Tenant.Entities;

public class FrameworkScoringProfile
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid FrameworkVersionId { get; set; }

    public string Name { get; set; } =
        string.Empty;

    public string Method { get; set; } =
        "None";

    public string? PresetKey { get; set; }

    public decimal InitialScore { get; set; }

    public bool AllowNegativeScores { get; set; }

    public decimal? MinimumScore { get; set; }

    public decimal? MaximumScore { get; set; }

    public FrameworkVersion FrameworkVersion { get; set; } =
        null!;

    public ICollection<FrameworkScoringRule>
        Rules { get; set; } =
            new List<FrameworkScoringRule>();
}