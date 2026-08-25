export interface FindingRelationship {

 findingId:string

 requirementId?:string

 evidenceIds:string[]

 assessmentId?:string

}


export function hasFindingEvidence(
 value:FindingRelationship,
){

 return value.evidenceIds.length > 0

}
