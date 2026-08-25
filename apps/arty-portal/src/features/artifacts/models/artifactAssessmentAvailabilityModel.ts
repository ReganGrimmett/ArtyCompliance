export interface ArtifactAssessmentAvailability {

artifactId:string

assessmentId:string

available:boolean

providerLicensed:boolean

}


export function isArtifactAvailableForAssessment(
availability:ArtifactAssessmentAvailability
){

return (
availability.available &&
availability.providerLicensed
)

}
