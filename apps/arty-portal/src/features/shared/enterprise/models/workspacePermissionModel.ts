export type WorkspaceActorType =
"Provider" |
"Organization"


export type WorkspacePermission =
"View" |
"Edit" |
"Manage"


export type WorkspacePermissionContext = {

actorType:WorkspaceActorType

permissions:WorkspacePermission[]

}


export function hasWorkspacePermission(
context:WorkspacePermissionContext,
permission:WorkspacePermission,
){

return context.permissions.includes(permission)

}
