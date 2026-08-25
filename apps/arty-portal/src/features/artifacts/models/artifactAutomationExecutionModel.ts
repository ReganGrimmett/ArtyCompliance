export type ArtifactAutomationState =
 | "Scheduled"
 | "Running"
 | "Completed"
 | "Failed"


export interface ArtifactAutomationExecution {

jobId:string

state:ArtifactAutomationState

}


export function automationSucceeded(
execution:ArtifactAutomationExecution
){

return execution.state === "Completed"

}
