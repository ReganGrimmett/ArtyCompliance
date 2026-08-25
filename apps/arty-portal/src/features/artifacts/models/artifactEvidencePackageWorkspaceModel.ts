export interface ArtifactEvidencePackage {

artifactId:string

required:number

collected:number

validated:number

}


export function evidenceComplete(
value:ArtifactEvidencePackage
){

return value.required === value.collected

}
