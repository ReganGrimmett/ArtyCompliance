export type POAMLifecycleState =
 | "Open"
 | "In Progress"
 | "Validation"
 | "Closed"


const transitions: Record<string, string[]> = {

 Open:["In Progress"],

 "In Progress":["Validation"],

 Validation:["Closed"],

 Closed:[]

}


export function canTransitionPOAM(
 from:POAMLifecycleState,
 to:POAMLifecycleState,
){

 return transitions[from].includes(to)

}
