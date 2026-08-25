export type DocumentGovernanceState =
| "Draft"
| "Review Requested"
| "Under Review"
| "Approved"
| "Published"


export function canRequestReview(
state:DocumentGovernanceState
){

return state === "Draft"

}


export function canPublish(
state:DocumentGovernanceState
){

return state === "Approved"

}
