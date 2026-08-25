export interface DocumentReviewAssignment {

documentId:string

reviewerId:string

assignedAt:string

completedAt?:string

status:
"Pending"
|
"InProgress"
|
"Completed"
|
"Rejected"

}


export function isReviewComplete(
assignment:DocumentReviewAssignment
){

return assignment.status==="Completed"

}
