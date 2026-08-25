export type POAMState =
"Draft"
|
"Active"
|
"In Progress"
|
"AtRisk"
|
"Completed"
|
"Closed"
|
"Validation"


export interface POAMRecord {

poamId:string

findingId:string

state:POAMState

ownerId:string

dueDate:string

}


export const transitions:Record<POAMState,POAMState[]> = {

Draft:[
"Active"
],

Active:[
"In Progress",
"AtRisk",
"Validation"
],

"In Progress":[
"Validation"
],

AtRisk:[
"Active",
"Validation"
],

Validation:[
"Completed"
],

Completed:[
"Closed"
],

Closed:[]

}



export function canTransitionPOAM(
current:POAMState,
next:POAMState
){

return (
transitions[current] ?? []
)
.includes(next)

}
