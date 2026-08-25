export type FindingState =
"Open"
|
"Assigned"
|
"Accepted"
|
"Remediation"
|
"Verification"
|
"Closed"


export interface FindingLifecycle {

findingId:string

state:FindingState

ownerId:string

}


export const transitions:Record<FindingState,FindingState[]> = {

Open:[
"Assigned",
"Remediation"
],

Assigned:[
"Remediation"
],

Accepted:[
"Remediation"
],

Remediation:[
"Verification"
],

Verification:[
"Closed"
],

Closed:[]

}


export function canTransitionFinding(
current:FindingState,
next:FindingState
){

return (
transitions[current] ?? []
)
.includes(next)

}
