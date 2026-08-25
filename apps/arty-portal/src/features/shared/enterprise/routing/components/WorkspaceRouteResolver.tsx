import {
workspaceExperienceRegistry,
} from "../registry/workspaceExperienceRegistry"


export function resolveWorkspaceRoute(

route:string

){

return workspaceExperienceRegistry.find(

item=>item.route===route

)

}
