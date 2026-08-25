export type FindingExceptionState =
| "Requested"
| "Under Review"
| "Approved"
| "Expired"
| "Rejected"


export interface FindingException {

state:FindingExceptionState

justification:string

approver?:string

}


export function isApproved(
exception:FindingException
){

return exception.state === "Approved"

}
