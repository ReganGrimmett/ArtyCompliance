namespace Arty.Api.Data.Tenant.Entities;

public class FrameworkScoringRule
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid FrameworkScoringProfileId { get; set; }

    public Guid FrameworkNodeId { get; set; }

    public decimal MetDelta { get; set; }

    public decimal NotMetDelta { get; set; }

    public decimal NeedsEvidenceDelta { get; set; }

    public decimal NotApplicableDelta { get; set; }

    public bool IsRequiredForCompletion { get; set; } =
        true;

    public FrameworkScoringProfile
        FrameworkScoringProfile { get; set; } =
            null!;

    public FrameworkNode FrameworkNode { get; set; } =
        null!;
}