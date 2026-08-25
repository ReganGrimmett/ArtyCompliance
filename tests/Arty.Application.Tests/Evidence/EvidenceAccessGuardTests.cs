using Arty.Application.Evidence.Authorization;
using Arty.Application.Evidence.Contracts;
using Xunit;


namespace Arty.Application.Tests.Evidence;


public sealed class EvidenceAccessGuardTests
{

    [Fact]
    public void Accepts_valid_organization_evidence_context()
    {

        var guard =
            new EvidenceAccessGuard();


        guard.Validate(
            new EvidenceAccessContext
            {

                ActorOrganizationId =
                    Guid.NewGuid(),


                TargetOrganizationId =
                    Guid.NewGuid(),


                IsProviderAccess =
                    false,


                CanViewOrganizationEvidence =
                    true

            });

    }



    [Fact]
    public void Rejects_missing_target_organization()
    {

        var guard =
            new EvidenceAccessGuard();


        Assert.Throws<UnauthorizedAccessException>(
            () =>
                guard.Validate(
                    new EvidenceAccessContext
                    {

                        ActorOrganizationId =
                            Guid.NewGuid(),


                        TargetOrganizationId =
                            Guid.Empty

                    }));

    }

}
