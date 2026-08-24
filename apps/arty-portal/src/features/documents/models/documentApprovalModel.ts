export type DocumentApprovalStatus =
 | "Draft"
 | "Review"
 | "Approved"
 | "Published"
 | "Rejected"


export interface DocumentApprovalState {

 status:DocumentApprovalStatus

 reviewer?:string

 approvedAt?:string

}


export function canPublishDocument(
 approval:DocumentApprovalState,
){

 return approval.status === "Approved"

}
