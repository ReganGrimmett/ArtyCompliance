export interface EvidenceReviewAssignment {

evidenceId:string

reviewerId:string

assignedAt:string

priority:
"Low"
|
"Medium"
|
"High"
|
"Critical"

status:
"Pending"
|
"InReview"
|
"Completed"

}


export function isPendingReview(
assignment:EvidenceReviewAssignment
){

return (
assignment.status==="Pending" ||
assignment.status==="InReview"
)

}
