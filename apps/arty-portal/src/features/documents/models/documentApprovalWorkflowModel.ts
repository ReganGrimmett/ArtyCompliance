export interface DocumentApproval {

documentId:string

approverId:string

approvedAt?:string

status:
"Pending"
|
"Approved"
|
"Rejected"

}


export function isApproved(
approval:DocumentApproval
){

return approval.status==="Approved"

}
