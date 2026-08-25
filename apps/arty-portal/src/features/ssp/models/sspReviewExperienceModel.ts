export type SSPReviewState =
| "Draft"
| "Review Requested"
| "Under Review"
| "Approved"
| "Published"


export function canRequestReview(
state:SSPReviewState
){

return state === "Draft"

}


export function canApprove(
state:SSPReviewState
){

return state === "Under Review"

}
