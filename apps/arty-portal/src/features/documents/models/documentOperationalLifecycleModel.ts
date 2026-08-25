export type DocumentLifecycleState =
"Draft"
|
"Review"
|
"Approved"
|
"Published"
|
"Archived"


export interface DocumentLifecycle {

documentId:string

state:DocumentLifecycleState

version:number

ownerId:string

lastModified:string

}


export function canTransitionDocument(
current:DocumentLifecycleState,
next:DocumentLifecycleState
){

const transitions:Record<
DocumentLifecycleState,
DocumentLifecycleState[]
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
