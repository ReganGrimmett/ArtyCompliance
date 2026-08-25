export interface WorkspaceSecurityRequirement {

permission:string

scope:string

}


export const workspaceSecurityRequirements:

WorkspaceSecurityRequirement[]=[

{
permission:"View",
scope:"shared",
},

{
permission:"Provider",
scope:"provider",
},

{
permission:"Organization",
scope:"organization",
},

]



export function hasWorkspacePermission(

requiredPermission:string,

permissions:string[]

){

return permissions.includes(requiredPermission)

}
