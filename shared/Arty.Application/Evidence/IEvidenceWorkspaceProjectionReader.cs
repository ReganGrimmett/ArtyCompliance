using Arty.Application.Evidence.Contracts;

namespace Arty.Application.Evidence;

public interface IEvidenceWorkspaceProjectionReader
{
    Task<EvidenceWorkspaceReadModel> ReadAsync(
        Guid targetOrganizationId,
        CancellationToken cancellationToken);
}