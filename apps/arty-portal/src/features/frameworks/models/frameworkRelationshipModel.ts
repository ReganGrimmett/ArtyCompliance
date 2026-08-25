export interface FrameworkRelationship {

 frameworkId:string

 requirementId?:string

 objectiveId?:string

 assessmentIds:string[]

 evidenceIds:string[]

}


export function hasFrameworkUsage(
 value:FrameworkRelationship,
){

 return (
  value.assessmentIds.length > 0 ||
  value.evidenceIds.length > 0
 )

}
