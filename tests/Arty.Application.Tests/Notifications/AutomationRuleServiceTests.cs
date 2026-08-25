using Arty.Application.Notifications;
using Arty.Application.Notifications.Contracts;
using Xunit;


namespace Arty.Application.Tests.Notifications;


public sealed class AutomationRuleServiceTests
{

    [Fact]
    public async Task Creates_automation_rule()
    {

        var service =
            new AutomationRuleService();


        var result =
            await service.CreateAsync(
                new CreateAutomationRuleRequest
                {

                    OrganizationId =
                        Guid.NewGuid(),

                    TriggerType =
                        "Finding.Created",

                    ActionType =
                        "CreateNotification",

                    Enabled =
                        true

                },
                CancellationToken.None);



        Assert.Equal(
            "Finding.Created",
            result.TriggerType);


        Assert.True(
            result.Enabled);

    }

}
