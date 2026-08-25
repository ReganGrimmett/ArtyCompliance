export type ArtifactAutomationState =
| "Scheduled"
| "Running"
| "Completed"
| "Failed"

export interface ArtifactAutomationJob {
id:string
artifactId:string
state:ArtifactAutomationState
}

export function completedJob(
job:ArtifactAutomationJob
){
return job.state === "Completed"
}
