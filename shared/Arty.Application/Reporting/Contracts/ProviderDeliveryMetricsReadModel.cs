namespace Arty.Application.Reporting.Contracts;


public sealed record ProviderDeliveryMetricsReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public int AssessmentsStarted { get; init; }


    public int AssessmentsCompleted { get; init; }


    public int AssessmentsInProgress { get; init; }


    public int AverageDaysToCompletion { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
