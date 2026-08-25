export type SSPLifecycleState =
"Draft"
|
"Review"
|
"Approved"
|
"Published"
|
"Archived"


export interface SSPLifecycle {

sspId:string

state:SSPLifecycleState

version:number

ownerId:string

}


export function canTransitionSSP(
current:SSPLifecycleState,
next:SSPLifecycleState
){

const transitions:Record<
SSPLifecycleState,
SSPLifecycleState[]
>= {

Draft:[
"Review"
],

Review:[
"Approved",
"Draft"
],

Approved:[
"Published",
"Review"
],

Published:[
"Archived"
],

Archived:[]

}


return transitions[current]
.includes(next)

}
