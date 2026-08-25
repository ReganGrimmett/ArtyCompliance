export interface EvidenceTraceability {

 requirementId?:string

 objectiveId?:string

 artifactId?:string

 evidenceId:string

 assessmentId?:string

 findingId?:string

}


export function hasEvidenceTraceability(
 value:EvidenceTraceability,
){

 return Boolean(
  value.artifactId ||
  value.requirementId ||
  value.assessmentId
 )

}
