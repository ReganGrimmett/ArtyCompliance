export type WorkspaceOwnership =
| "Provider"
| "Organization"


export interface WorkspacePermission {

ownership:WorkspaceOwnership

canEdit:boolean

canExport:boolean

}


export function isProtectedProviderContent(
permission:WorkspacePermission
){

return (
permission.ownership === "Provider" &&
!permission.canEdit &&
!permission.canExport
)

}
