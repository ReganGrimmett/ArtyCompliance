export interface ArtifactApplicabilityWorkspace {

frameworks:string[]

technologies:string[]

serviceAgreements:string[]

assessments:string[]

}


export function hasApplicability(
value:ArtifactApplicabilityWorkspace
){

return (
value.frameworks.length > 0 ||
value.technologies.length > 0 ||
value.serviceAgreements.length > 0 ||
value.assessments.length > 0
)

}
