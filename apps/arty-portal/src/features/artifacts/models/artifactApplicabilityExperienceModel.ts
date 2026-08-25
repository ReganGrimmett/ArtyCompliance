export interface ArtifactApplicability {

 framework?:string

 technology?:string

 serviceAgreement?:string

 assessment?:string

}


export function hasApplicability(
 value:ArtifactApplicability
){

 return Boolean(
  value.framework ||
  value.technology ||
  value.serviceAgreement ||
  value.assessment
 )

}
