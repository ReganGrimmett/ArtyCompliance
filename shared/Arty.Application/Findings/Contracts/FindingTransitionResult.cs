namespace Arty.Application.Findings.Contracts;


public sealed record FindingTransitionResult
{

    public required Guid FindingId { get; init; }


    public required FindingLifecycleStatus PreviousStatus { get; init; }


    public required FindingLifecycleStatus NewStatus { get; init; }


    public required DateTime TransitionedAtUtc { get; init; }

}
