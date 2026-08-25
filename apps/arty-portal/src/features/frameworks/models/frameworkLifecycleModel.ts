export type FrameworkLifecycleState =
"Draft"
|
"Published"
|
"Deprecated"
|
"Archived"


export interface FrameworkLifecycle {

frameworkId:string

state:FrameworkLifecycleState

version:number

ownerId:string

}


export function canTransitionFramework(
current:FrameworkLifecycleState,
next:FrameworkLifecycleState
){

const transitions:Record<
FrameworkLifecycleState,
FrameworkLifecycleState[]
>= {

Draft:[
"Published"
],

Published:[
"Deprecated",
"Archived"
],

Deprecated:[
"Archived"
],

Archived:[]

}


return transitions[current]
.includes(next)

}
