export interface WorkspacePermission {

 workspace:string

 action:string

 allowed:boolean

}


export function canAccessWorkspace(
 permission:WorkspacePermission
){

 return permission.allowed

}
