export type SSPLifecycleState =
 | "Draft"
 | "Review"
 | "Approved"
 | "Published"
 | "Archived"


const transitions: Record<string, string[]> = {

 Draft:["Review"],

 Review:["Approved"],

 Approved:["Published"],

 Published:["Archived"],

 Archived:[]

}


export function canTransitionSSP(
 from:SSPLifecycleState,
 to:SSPLifecycleState,
){

 return transitions[from].includes(to)

}
