export interface WorkspaceActionContext {

owner:"Provider"|"Organization"

canEdit:boolean

canApprove:boolean

canPublish:boolean

}


export function canModifyWorkspace(
context:WorkspaceActionContext
){

return context.canEdit

}


export function canApproveWorkspace(
context:WorkspaceActionContext
){

return context.canApprove

}
