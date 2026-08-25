export interface ArtifactAutomationExecution {

executionId:string

jobId:string

startedAt:string

completedAt?:string

success:boolean

generatedEvidenceCount:number

}


export function generatedEvidenceExists(
execution:ArtifactAutomationExecution
){

return (
execution.success &&
execution.generatedEvidenceCount > 0
)

}
