using Arty.Application.Notifications.Contracts;


namespace Arty.Application.Notifications;


public sealed class AutomationRuleService :
    IAutomationRuleService
{


    public Task<IReadOnlyList<AutomationRuleReadModel>> GetRulesAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<AutomationRuleReadModel> result =
        Array.Empty<AutomationRuleReadModel>();


        return Task.FromResult(result);

    }



    public Task<AutomationRuleReadModel> CreateAsync(
        CreateAutomationRuleRequest request,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new AutomationRuleReadModel
            {

                RuleId =
                    Guid.NewGuid(),

                OrganizationId =
                    request.OrganizationId,

                TriggerType =
                    request.TriggerType,

                ActionType =
                    request.ActionType,

                Enabled =
                    request.Enabled

            });

    }

}
