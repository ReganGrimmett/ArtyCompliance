using Arty.Application.Findings.Authorization;
using Arty.Application.Findings.Contracts;
using Xunit;


namespace Arty.Application.Tests.Findings;


public sealed class FindingAccessGuardTests
{

    [Fact]
    public void Allows_provider_access_to_internal_notes()
    {

        var guard =
            new FindingAccessGuard();


        guard.Validate(
            new FindingAccessContext
            {

                ActorOrganizationId =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    Guid.NewGuid(),

                IsProviderAccess =
                    true,

                CanViewProviderInternalNotes =
                    true

            });

    }



    [Fact]
    public void Blocks_organization_access_to_provider_notes()
    {

        var guard =
            new FindingAccessGuard();


        Assert.Throws<UnauthorizedAccessException>(
            () =>
                guard.Validate(
                    new FindingAccessContext
                    {

                        ActorOrganizationId =
                            Guid.NewGuid(),

                        TargetOrganizationId =
                            Guid.NewGuid(),

                        IsProviderAccess =
                            false,

                        CanViewProviderInternalNotes =
                            true

                    }));

    }

}
