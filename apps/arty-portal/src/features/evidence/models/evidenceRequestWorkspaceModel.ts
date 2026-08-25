export type EvidenceRequestState =
| "Draft"
| "Requested"
| "Assigned"
| "Submitted"
| "Under Review"
| "Accepted"


export interface EvidenceRequest {

id:string

artifact:string

assignee:string

state:EvidenceRequestState

}


export function isRequested(
request:EvidenceRequest
){

return request.state === "Requested"

}
