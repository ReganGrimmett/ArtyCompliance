export interface WorkflowAction {

 id:string

 label:string

 allowed:boolean

}


export function availableActions(
 actions:WorkflowAction[]
){

 return actions.filter(
  x=>x.allowed
 )

}
