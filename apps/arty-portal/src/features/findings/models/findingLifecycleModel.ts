export type FindingLifecycleState =
 | "Open"
 | "Assigned"
 | "Remediation"
 | "Validation"
 | "Closed"


const transitions: Record<string, string[]> = {

 Open:["Assigned"],

 Assigned:["Remediation"],

 Remediation:["Validation"],

 Validation:["Closed"],

 Closed:[]

}


export function canTransitionFinding(
 from:FindingLifecycleState,
 to:FindingLifecycleState,
){

 return transitions[from].includes(to)

}
