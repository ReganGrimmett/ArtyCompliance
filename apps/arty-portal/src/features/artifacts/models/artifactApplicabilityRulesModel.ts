export interface ArtifactApplicabilityRules {

frameworks:string[]

technologies:string[]

serviceAgreements:string[]

assessments:string[]

}


export function hasArtifactScope(
rules:ArtifactApplicabilityRules
){

return (
rules.frameworks.length > 0 ||
rules.technologies.length > 0 ||
rules.serviceAgreements.length > 0 ||
rules.assessments.length > 0
)

}
