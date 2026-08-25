export type EvidenceRequestState =
| "Draft"
| "Requested"
| "Assigned"
| "Submitted"
| "Under Review"
| "Accepted"


export interface EvidenceRequest {

artifactId?: string

owner?: string
dueDate?: string
id:string
state:EvidenceRequestState
assignee?: string
}


export function isSubmitted(
request:EvidenceRequest
){
return request.state === "Submitted"
}


export function isEvidenceSubmitted(
request: EvidenceRequest
){

return request.state === "Submitted"

}
