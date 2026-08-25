export interface SSPTraceability {

requirementId:string

objectiveId:string

documentIds:string[]

artifactIds:string[]

evidenceIds:string[]

assessmentIds:string[]

}


export function hasEvidenceSupport(
trace:SSPTraceability
){

return trace.evidenceIds.length > 0

}
