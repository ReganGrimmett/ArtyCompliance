using Arty.Application.Notifications;
using Arty.Application.Notifications.Contracts;
using Xunit;


namespace Arty.Application.Tests.Notifications;


public sealed class AutomationEventProcessorTests
{

    [Fact]
    public void Catalog_contains_supported_events()
    {

        Assert.NotEmpty(
            AutomationTriggerCatalog.Items);


        Assert.Contains(
            AutomationTriggerCatalog.Items,
            x =>
                x.EventType ==
                "Assessment.Created");

    }

}
