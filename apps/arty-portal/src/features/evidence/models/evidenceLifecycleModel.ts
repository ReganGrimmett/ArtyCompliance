export type EvidenceLifecycleState =
 | "Requested"
 | "Submitted"
 | "Under Review"
 | "Accepted"
 | "Historical"


const transitions: Record<string, string[]> = {

 Requested:["Submitted"],

 Submitted:["Under Review"],

 "Under Review":["Accepted"],

 Accepted:["Historical"],

 Historical:[]

}


export function canTransitionEvidence(
 from:EvidenceLifecycleState,
 to:EvidenceLifecycleState,
){

 return transitions[from].includes(to)

}
