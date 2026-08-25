export interface ArtifactRelationships {

artifactId?: string

requirementCount?: number

documentCount?: number
evidenceCount?: number

assessmentCount?: number

requirements?:string[]

objectives?:string[]

evidence?:string[]

assessments?:string[]

findings?:string[]

}


export function hasRelationships(
value:ArtifactRelationships
){

return (
(value.requirements?.length ?? 0) > 0 ||
(value.evidence?.length ?? 0) > 0 ||
(value.assessments?.length ?? 0) > 0 ||
(value.findings?.length ?? 0) > 0 ||
(value.requirementCount ?? 0) > 0 ||
(value.documentCount ?? 0) > 0 ||
(value.evidenceCount ?? 0) > 0 ||
(value.assessmentCount ?? 0) > 0
)

}


export function hasArtifactRelationships(
value: ArtifactRelationships
){

return (
(value.requirements?.length ?? 0) > 0 ||
(value.objectives?.length ?? 0) > 0 ||
(value.evidence?.length ?? 0) > 0 ||
(value.assessments?.length ?? 0) > 0 ||
(value.findings?.length ?? 0) > 0 ||
(value.requirementCount ?? 0) > 0 ||
(value.documentCount ?? 0) > 0 ||
(value.evidenceCount ?? 0) > 0 ||
(value.assessmentCount ?? 0) > 0 ||
Boolean(value.artifactId)
)

}
