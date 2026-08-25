export interface SSPApproval {

sspId:string

approverId:string

status:
"Pending"
|
"Approved"
|
"Rejected"

approvedAt?:string

}


export function isSSPApproved(
approval:SSPApproval
){

return approval.status==="Approved"

}
