import {
lazy,
} from "react"


export interface WorkspaceComponentDefinition {

id:string

route:string

component:React.LazyExoticComponent<React.ComponentType>

}



export const workspaceComponentRegistry:

WorkspaceComponentDefinition[]=[

{
id:"dashboard",
route:"/dashboard",
component:lazy(
()=>import("../../../../dashboard/components/workspace/DashboardWorkspaceExperience")
),
},

{
id:"reporting",
route:"/reports",
component:lazy(
()=>import("../../../../reporting/analytics/components/ReportingAnalyticsWorkspace")
),
},

{
id:"calendar",
route:"/calendar",
component:lazy(
()=>import("../../../../calendar/components/workspace/CalendarWorkspaceExperience")
),
},

{
id:"notifications",
route:"/notifications",
component:lazy(
()=>import("../../../../notifications/components/workspace/NotificationsWorkspaceExperience")
),
},

{
id:"tasks",
route:"/compliance/tasks",
component:lazy(
()=>import("../../../../tasks/components/workspace/TasksWorkspaceExperience")
),
},

]



export function resolveWorkspaceComponent(

route:string

){

return workspaceComponentRegistry.find(

item=>item.route===route

)

}
