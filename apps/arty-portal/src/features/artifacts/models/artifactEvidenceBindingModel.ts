export interface ArtifactEvidenceBinding {

artifactId:string

evidenceId:string

requirementId:string

objectiveId?:string

}


export function validatesEvidenceBinding(
binding:ArtifactEvidenceBinding
){

return Boolean(
binding.artifactId &&
binding.evidenceId &&
binding.requirementId
)

}
