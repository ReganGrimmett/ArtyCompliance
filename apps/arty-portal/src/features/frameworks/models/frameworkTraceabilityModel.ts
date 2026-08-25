export interface FrameworkTraceability {

frameworkId:string

requirementId:string

artifactCount:number

documentCount:number

evidenceCount:number

assessmentCount:number

}


export function hasComplianceUsage(
trace:FrameworkTraceability
){

return (
trace.assessmentCount > 0 ||
trace.evidenceCount > 0 ||
trace.documentCount > 0 ||
trace.artifactCount > 0
)

}
