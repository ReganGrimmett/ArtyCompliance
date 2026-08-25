export type DocumentGovernanceState =
 | "Draft"
 | "Review"
 | "Approved"
 | "Published"
 | "Archived"


export function canPublish(
 state:DocumentGovernanceState
){

 return state === "Approved"

}
