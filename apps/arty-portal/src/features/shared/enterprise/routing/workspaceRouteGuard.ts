import type {
WorkspaceRouteDefinition,
} from "../models/routing/workspaceRouteModel"


export function canAccessWorkspaceRoute(

route:WorkspaceRouteDefinition,

workspaceType:string,

permissions:string[]

){

const scopeAllowed =

route.scope==="shared"

||

route.scope===workspaceType.toLowerCase()



if(!scopeAllowed){

return false

}


return permissions.includes(
route.permission
)

}
