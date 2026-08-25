export type EvidenceSubmissionState =
 | "Draft"
 | "Requested"
 | "Assigned"
 | "Submitted"
 | "Under Review"
 | "Accepted"


export interface EvidenceSubmissionWorkflow {

id:string

artifactId:string

owner:string

state:EvidenceSubmissionState

}


export function isSubmitted(
evidence:EvidenceSubmissionWorkflow
){

return evidence.state === "Submitted"

}
