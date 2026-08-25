export interface EvidenceReviewItem {

id:string

artifact:string

requirement:string

submitter:string

status:string

}


export function requiresReview(
item:EvidenceReviewItem
){

return item.status === "Under Review"

}
