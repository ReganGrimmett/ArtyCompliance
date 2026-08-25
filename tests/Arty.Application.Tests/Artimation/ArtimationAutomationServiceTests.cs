using Arty.Application.Artimation;
using Arty.Application.Artimation.Contracts;
using Xunit;

namespace Arty.Application.Tests.Artimation;


public sealed class ArtimationAutomationServiceTests
{

    [Fact]
    public async Task Returns_automation_definitions_for_organization()
    {
        var service =
            new ArtimationAutomationService();

        var result =
            await service.GetDefinitionsAsync(
                Guid.NewGuid(),
                CancellationToken.None);

        Assert.NotNull(result);
    }


    [Fact]
    public async Task Creates_governed_automation_definition()
    {
        var service =
            new ArtimationAutomationService();

        var organizationId =
            Guid.NewGuid();

        var result =
            await service.CreateAsync(
                new CreateArtimationAutomationRequest
                {
                    OrganizationId =
                        organizationId,

                    Name =
                        "Evidence Collection",

                    TriggerType =
                        "Assessment.StatusChanged",

                    RunnerType =
                        "Windows",

                    Enabled =
                        true
                },
                CancellationToken.None);

        Assert.NotEqual(
            Guid.Empty,
            result.AutomationId);

        Assert.Equal(
            organizationId,
            result.OrganizationId);

        Assert.Equal(
            "Evidence Collection",
            result.Name);

        Assert.True(
            result.Enabled);
    }

}
