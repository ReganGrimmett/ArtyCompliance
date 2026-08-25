export type DashboardAudience =
    | "provider"
    | "organization"


export interface DashboardWidgetConfiguration {

    widgetId:string

    audience:DashboardAudience

    order:number

    visible:boolean

    width:
        | "small"
        | "medium"
        | "large"

}


export const defaultProviderDashboardConfiguration:
DashboardWidgetConfiguration[]=[

    {
        widgetId:"provider-assessment-portfolio",
        audience:"provider",
        order:1,
        visible:true,
        width:"large",
    },

    {
        widgetId:"provider-performance",
        audience:"provider",
        order:2,
        visible:true,
        width:"medium",
    },

]


export const defaultOrganizationDashboardConfiguration:
DashboardWidgetConfiguration[]=[

    {
        widgetId:"organization-readiness",
        audience:"organization",
        order:1,
        visible:true,
        width:"large",
    },

    {
        widgetId:"organization-activity",
        audience:"organization",
        order:2,
        visible:true,
        width:"medium",
    },

]
