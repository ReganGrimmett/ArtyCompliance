export interface WorkspaceSecurityPolicy {

workspace:string

requiredScope:string

requiredPermissions:string[]

}



export const workspaceSecurityPolicies:

WorkspaceSecurityPolicy[]=[

{
workspace:"Provider Operations",
requiredScope:"provider",
requiredPermissions:[
"Provider",
"View",
],
},

{
workspace:"Organizations",
requiredScope:"provider",
requiredPermissions:[
"Provider",
],
},

{
workspace:"Assessment",
requiredScope:"shared",
requiredPermissions:[
"View",
],
},

{
workspace:"Reporting",
requiredScope:"shared",
requiredPermissions:[
"View",
],
},

{
workspace:"Notifications",
requiredScope:"shared",
requiredPermissions:[
"View",
],
},

]



export function resolveWorkspaceSecurityPolicy(

workspace:string

){

return workspaceSecurityPolicies.find(

item=>item.workspace===workspace

)

}
