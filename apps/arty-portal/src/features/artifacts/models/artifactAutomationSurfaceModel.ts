export interface ArtifactAutomationSurface {

 id:string

 artifactId:string

 runner:string

 status:
  | "Queued"
  | "Running"
  | "Completed"
  | "Failed"

 lastExecution?:string

}


export function automationCompleted(
 job:ArtifactAutomationSurface,
){

 return job.status === "Completed"

}
