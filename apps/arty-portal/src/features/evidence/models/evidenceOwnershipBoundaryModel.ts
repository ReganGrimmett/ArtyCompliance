export interface EvidenceOwnershipBoundary {

evidenceId:string

owner:
"Organization"
|
"Provider"

storageLocation:string

}


export function isOrganizationOwnedEvidence(
boundary:EvidenceOwnershipBoundary
){

return (
boundary.owner==="Organization"
)

}
