export type DocumentReviewState =
| "Review"
| "Draft"
| "Review Requested"
| "Under Review"
| "Approved"
| "Published"


export function canPublish(
state:DocumentReviewState
){

return state === "Approved"

}


export function canMoveDocumentForward(
current: DocumentReviewState,
next: DocumentReviewState
){

return current !== next && next !== "Draft"

}
