export interface EvidenceSubmission {

 id:string

 fileName:string

 owner:string

 source:string

 collectedAt:string

 expiresAt?:string

 reviewStatus:
 | "Pending"
 | "Accepted"
 | "Rejected"

}


export function requiresReview(
 evidence:EvidenceSubmission
){

 return evidence.reviewStatus === "Pending"

}
