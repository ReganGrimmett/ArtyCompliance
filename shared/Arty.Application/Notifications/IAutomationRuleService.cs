using Arty.Application.Notifications.Contracts;


namespace Arty.Application.Notifications;


public interface IAutomationRuleService
{

    Task<IReadOnlyList<AutomationRuleReadModel>> GetRulesAsync(
        Guid organizationId,
        CancellationToken cancellationToken);



    Task<AutomationRuleReadModel> CreateAsync(
        CreateAutomationRuleRequest request,
        CancellationToken cancellationToken);

}
