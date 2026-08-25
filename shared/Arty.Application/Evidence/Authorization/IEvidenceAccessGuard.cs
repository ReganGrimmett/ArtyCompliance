using Arty.Application.Evidence.Contracts;


namespace Arty.Application.Evidence.Authorization;


public interface IEvidenceAccessGuard
{

    void Validate(
        EvidenceAccessContext context);

}
