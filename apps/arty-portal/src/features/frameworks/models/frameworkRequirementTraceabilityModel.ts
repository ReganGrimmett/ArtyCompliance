export interface FrameworkRequirementTraceability {

requirementId:string

controlId:string

objectiveId:string

artifactIds:string[]

evidenceIds:string[]

assessmentIds:string[]

findingIds:string[]

}


export function hasCoverage(
trace:FrameworkRequirementTraceability
){

return (
trace.requirementId.length > 0 &&
trace.assessmentIds.length > 0
)

}
