export type DocumentGovernanceState =
 | "Draft"
 | "Review Requested"
 | "Under Review"
 | "Approved"
 | "Published"
 | "Archived"


export function canApprove(
state:DocumentGovernanceState
){

return state === "Under Review"

}


export function canPublish(
state:DocumentGovernanceState
){

return state === "Approved"

}
