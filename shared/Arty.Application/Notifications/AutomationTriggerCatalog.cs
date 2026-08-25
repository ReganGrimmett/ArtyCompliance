using Arty.Application.Notifications.Contracts;


namespace Arty.Application.Notifications;


public static class AutomationTriggerCatalog
{

    public static IReadOnlyList<AutomationTriggerCatalogItem> Items =>
    new List<AutomationTriggerCatalogItem>
    {

        new()
        {
            EventType =
                "Assessment.Created",

            Description =
                "A new assessment is created.",

            Enabled =
                true
        },


        new()
        {
            EventType =
                "Assessment.StatusChanged",

            Description =
                "Assessment workflow status changes.",

            Enabled =
                true
        },


        new()
        {
            EventType =
                "Evidence.ExpirationApproaching",

            Description =
                "Evidence expiration threshold reached.",

            Enabled =
                true
        },


        new()
        {
            EventType =
                "Finding.Created",

            Description =
                "A new finding is created.",

            Enabled =
                true
        }

    };

}
