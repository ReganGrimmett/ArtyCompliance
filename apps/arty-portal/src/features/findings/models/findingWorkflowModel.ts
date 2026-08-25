export type FindingState =
 | "Open"
 | "Assigned"
 | "Remediation"
 | "Validation"
 | "Closed"


export interface FindingWorkflow {

 id:string

 state:FindingState

 owner?:string

}


export function canCloseFinding(
 finding:FindingWorkflow
){

 return finding.state === "Validation"

}
