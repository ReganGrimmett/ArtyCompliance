export type EvidenceLifecycleState =
"Requested"
|
"Submitted"
|
"UnderReview"
|
"Validated"
|
"Rejected"
|
"Expired"


export interface EvidenceLifecycle {

evidenceId:string

state:EvidenceLifecycleState

ownerId:string

artifactId:string

requirementId:string

}


export function canTransitionEvidence(
current:EvidenceLifecycleState,
next:EvidenceLifecycleState
){

const transitions:Record<
EvidenceLifecycleState,
EvidenceLifecycleState[]
>= {

Requested:[
"Submitted"
],

Submitted:[
"UnderReview"
],

UnderReview:[
"Validated",
"Rejected"
],

Validated:[
"Expired"
],

Rejected:[
"Submitted"
],

Expired:[]

}


return transitions[current]
.includes(next)

}
