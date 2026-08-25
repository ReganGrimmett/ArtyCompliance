export interface EvidenceRequest {

 id:string

 evidenceId:string

 requestedBy:string

 assignedTo?:string

 dueDate?:string

 status:
  | "Open"
  | "Submitted"
  | "Closed"

}


export function isEvidenceRequestOpen(
 request:EvidenceRequest,
){

 return request.status === "Open"

}
