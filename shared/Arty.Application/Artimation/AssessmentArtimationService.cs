using Arty.Application.Artimation.Contracts;

namespace Arty.Application.Artimation;

// Retired placeholder facade. Canonical Organization-scoped APIs serve persisted data.
public sealed class AssessmentArtimationService : IAssessmentArtimationService
{
    public Task<AssessmentArtimationSummaryReadModel> GetSummaryAsync(Guid assessmentId,CancellationToken cancellationToken) => throw Unavailable();
    private static NotSupportedException Unavailable() => new("Use canonical Organization-scoped Artimation workspace APIs.");
}
