export interface WorkspaceAction {

 id:string

 label:string

 enabled:boolean

 permission:string

}


export function canExecuteWorkspaceAction(
 action:WorkspaceAction,
){

 return action.enabled

}
