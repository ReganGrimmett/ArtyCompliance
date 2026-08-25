export type SSPReviewState =
| "Draft"
| "Review Requested"
| "Under Review"
| "Approved"
| "Published"


export function canApprove(
state:SSPReviewState
){

return state === "Under Review"

}


export function canPublish(
state:SSPReviewState
){

return state === "Approved"

}
