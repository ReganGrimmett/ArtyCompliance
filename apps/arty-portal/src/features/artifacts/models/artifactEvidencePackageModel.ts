export interface ArtifactEvidencePackage {
artifactId:string
required:number
collected:number
validated:number
}

export function evidenceReady(
value:ArtifactEvidencePackage
){
return (
value.required === value.validated
)
}
