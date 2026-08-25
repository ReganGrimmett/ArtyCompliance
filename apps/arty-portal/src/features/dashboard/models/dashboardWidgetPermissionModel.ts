export type DashboardWidgetScope =
"provider"
|
"organization"


export interface DashboardWidgetPermission {

widgetId:string

scope:DashboardWidgetScope

requiredPermission:string

}


export const dashboardWidgetPermissions:

DashboardWidgetPermission[]=[

{
widgetId:"managed-orgs",
scope:"provider",
requiredPermission:"ProviderDashboard.View",
},

{
widgetId:"assessment-volume",
scope:"provider",
requiredPermission:"ProviderDashboard.View",
},

{
widgetId:"qa-workload",
scope:"provider",
requiredPermission:"ProviderDashboard.View",
},

{
widgetId:"assessment-progress",
scope:"organization",
requiredPermission:"OrganizationDashboard.View",
},

{
widgetId:"evidence-health",
scope:"organization",
requiredPermission:"OrganizationDashboard.View",
},

{
widgetId:"findings",
scope:"organization",
requiredPermission:"OrganizationDashboard.View",
},

{
widgetId:"tasks",
scope:"organization",
requiredPermission:"OrganizationDashboard.View",
},

]
