import {
dashboardWidgetPermissions,
} from "../models/dashboardWidgetPermissionModel"


export function canRenderDashboardWidget(

widgetId:string,

workspaceType:string,

permissions:string[]

){

const rule =
dashboardWidgetPermissions.find(
item=>item.widgetId===widgetId
)


if(!rule){

return false

}


if(
workspaceType.toLowerCase()
!==
rule.scope
){

return false

}


return permissions.includes(
rule.requiredPermission
)

}
