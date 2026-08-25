export interface ArtifactEvidencePackage {

artifactId:string

requiredEvidence:number

collectedEvidence:number

}


export function evidencePackageComplete(
packageState:ArtifactEvidencePackage
){

return (
packageState.requiredEvidence ===
packageState.collectedEvidence
)

}
