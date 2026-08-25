export interface WorkflowAction {

 id:string

 label:string

 permissionRequired?:string

 requiresConfirmation:boolean

}


export function requiresConfirmation(
 action:WorkflowAction
){

 return action.requiresConfirmation

}
