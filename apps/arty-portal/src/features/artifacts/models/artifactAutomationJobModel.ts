export type AutomationJobState =
"Created"
|
"Running"
|
"Completed"
|
"Failed"


export interface ArtifactAutomationJob {

jobId:string

artifactId:string

providerOwnedLogic:boolean

state:AutomationJobState

}


export function canExecuteAutomation(
job:ArtifactAutomationJob
){

return (
job.state==="Created" &&
job.providerOwnedLogic
)

}
