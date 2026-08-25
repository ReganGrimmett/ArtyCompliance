import type {
    DashboardWidget,
} from "./enterpriseDashboardModel"


export interface DashboardRegistry {

    providerWidgets:
        DashboardWidget[]

    organizationWidgets:
        DashboardWidget[]

}


export const dashboardRegistry:
DashboardRegistry={

providerWidgets:[

    {
        id:"provider-assessment-portfolio",
        title:"Assessment Portfolio",
        type:"workspace",
        size:"large",
    },

    {
        id:"provider-performance",
        title:"Provider Performance",
        type:"metric",
        size:"medium",
    },

],

organizationWidgets:[

    {
        id:"organization-readiness",
        title:"Organization Readiness",
        type:"readiness",
        size:"large",
    },

    {
        id:"organization-activity",
        title:"Recent Activity",
        type:"activity",
        size:"medium",
    },

],

}
