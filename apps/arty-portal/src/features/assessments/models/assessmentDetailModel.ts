export interface AssessmentDetailContext {
  assessmentId:string
  organizationName:string
  framework:string
  lifecycleStatus:string
  scope?:string
  c3pao?:string
  providerResources:string[]
}


export function createAssessmentDetailContext(
 context:AssessmentDetailContext
){
 return context
}
