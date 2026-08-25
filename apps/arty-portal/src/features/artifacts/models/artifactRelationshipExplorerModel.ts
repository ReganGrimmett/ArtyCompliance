export interface ArtifactRelationshipGraph {

requirements:string[]

objectives:string[]

evidence:string[]

assessments:string[]

findings:string[]

}


export function hasArtifactRelationships(
graph:ArtifactRelationshipGraph
){

return (
graph.requirements.length > 0 ||
graph.evidence.length > 0 ||
graph.assessments.length > 0
)

}
