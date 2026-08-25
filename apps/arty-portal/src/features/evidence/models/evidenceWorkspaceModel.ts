export interface EvidenceWorkspaceState {

 id:string

 name:string

 status:
  | "Missing"
  | "Requested"
  | "Collected"
  | "Reviewed"

 ownerType:
  | "Provider"
  | "Organization"

 expirationDate?:string

}


export function requiresEvidenceReview(
 evidence:EvidenceWorkspaceState,
){

 return evidence.status === "Collected"

}
