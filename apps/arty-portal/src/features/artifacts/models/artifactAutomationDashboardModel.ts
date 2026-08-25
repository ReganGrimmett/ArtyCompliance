export type ArtifactAutomationStatus =
| "Scheduled"
| "Running"
| "Completed"
| "Failed"


export interface ArtifactAutomationJob {

id:string

artifact:string

status:ArtifactAutomationStatus

}


export function jobCompleted(
job:ArtifactAutomationJob
){

return job.status === "Completed"

}
