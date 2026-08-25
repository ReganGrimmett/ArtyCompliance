export type EvidencePackageState =
"Draft"
|
"Generated"
|
"Validated"
|
"Released"
|
"Archived"


export interface ArtifactEvidencePackage {

packageId:string

artifactId:string

assessmentId:string

state:EvidencePackageState

createdBy:string

organizationOwnedContent:boolean

}


export function canReleaseEvidencePackage(
packageState:EvidencePackageState
){

return (
packageState==="Validated"
)

}
