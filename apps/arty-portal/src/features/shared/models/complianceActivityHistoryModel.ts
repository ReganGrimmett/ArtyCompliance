export type ComplianceActivityType =
| "Created"
| "Updated"
| "Reviewed"
| "Approved"
| "Published"
| "Evidence Added"
| "Assessment Linked"
| "Finding Created"
| "Remediation Completed"


export interface ComplianceActivity {

objectType:string

objectId:string

action:ComplianceActivityType

user:string

timestamp:string

}


export function hasActivity(
events:ComplianceActivity[]
){

return events.length > 0

}
