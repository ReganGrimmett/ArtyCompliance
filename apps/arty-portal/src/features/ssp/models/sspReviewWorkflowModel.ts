export interface SSPReviewAssignment {

sspId:string

reviewerId:string

assignedAt:string

status:
"Pending"
|
"InReview"
|
"Completed"
|
"Rejected"

}


export function isSSPReviewComplete(
review:SSPReviewAssignment
){

return review.status==="Completed"

}

export function canPublish(
state:string
){

return state==="Approved"

}
