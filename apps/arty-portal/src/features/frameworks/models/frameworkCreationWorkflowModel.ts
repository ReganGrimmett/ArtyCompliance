export type FrameworkCreationState =
| "Draft"
| "Structure"
| "Import"
| "Validation"
| "Published"


export interface FrameworkCreationWorkflow {

name:string

version:string

state:FrameworkCreationState

}


export function canPublish(
workflow:FrameworkCreationWorkflow
){

return workflow.state === "Validation"

}
