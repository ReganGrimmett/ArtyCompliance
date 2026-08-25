export interface EvidenceRequest {

requestId:string

artifactId:string

requirementId:string

assignedTo:string

dueDate?:string

state:
"Requested"
|
"Submitted"
|
"Completed"

}


export function isEvidenceRequestOpen(
request:EvidenceRequest
){

return (
request.state !== "Completed"
)

}
