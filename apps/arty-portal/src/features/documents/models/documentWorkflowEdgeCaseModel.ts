export interface DocumentWorkflowValidation {

currentState:string

requestedState:string

}


export function isArchivedDocumentMutable(
state:string
){

return state !== "Archived"

}


export function requiresApprovalBeforePublish(
approved:boolean
){

return approved

}
