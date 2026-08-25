export interface FrameworkRelationships {

 assessments:number

 requirements:number

 evidence:number

 findings:number

}


export function hasFrameworkUsage(
 value:FrameworkRelationships
){

 return (
  value.assessments > 0 ||
  value.requirements > 0 ||
  value.evidence > 0 ||
  value.findings > 0
 )

}
