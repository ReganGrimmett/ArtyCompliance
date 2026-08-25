export interface ArtifactAutomationJob {

 id:string

 artifactId:string

 runner:string

 status:
  | "Queued"
  | "Running"
  | "Completed"
  | "Failed"

 lastRun?:string

}


export function automationSucceeded(
 job:ArtifactAutomationJob,
){

 return job.status === "Completed"

}
