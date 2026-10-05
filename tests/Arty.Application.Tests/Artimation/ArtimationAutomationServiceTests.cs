using Arty.Application.Artimation;
using Arty.Application.Artimation.Contracts;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationAutomationServiceTests
{
    [Fact]
    public async Task Retired_facade_cannot_return_empty_inventory_as_production_data() =>
        await Assert.ThrowsAsync<NotSupportedException>(()=>new ArtimationAutomationService().GetDefinitionsAsync(Guid.NewGuid(),CancellationToken.None));
    [Fact]
    public async Task Retired_creation_cannot_issue_a_fake_unpersisted_automation() =>
        await Assert.ThrowsAsync<NotSupportedException>(()=>new ArtimationAutomationService().CreateAsync(new CreateArtimationAutomationRequest
            {OrganizationId=Guid.NewGuid(),Name="Unsafe",TriggerType="Manual",RunnerType="Windows",Enabled=true},CancellationToken.None));
}
