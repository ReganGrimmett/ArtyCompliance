namespace Arty.Application.Reporting.Contracts;


public sealed record ProviderPortfolioReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public int ManagedOrganizations { get; init; }


    public int ActiveAssessments { get; init; }


    public int CompletedAssessments { get; init; }


    public decimal AverageAssessmentProgress { get; init; }


    public int OpenFindings { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
