using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings.Authorization;


public interface IFindingAccessGuard
{

    void Validate(
        FindingAccessContext context);

}
