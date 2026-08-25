export interface ArtifactApplicability {
frameworks:string[]
technologies:string[]
assessments:string[]
}

export function hasApplicability(
value:ArtifactApplicability
){
return (
value.frameworks.length > 0 ||
value.technologies.length > 0 ||
value.assessments.length > 0
)
}
