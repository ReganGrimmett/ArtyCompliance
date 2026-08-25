import type {
DocumentLifecycleState
} from "./documentOperationalLifecycleModel"


export interface DocumentWorkflowRequest {

documentId:string

actorId:string

currentState:DocumentLifecycleState

requestedState:DocumentLifecycleState

}


export interface DocumentWorkflowResult {

success:boolean

newState?:DocumentLifecycleState

reason?:string

}


export function validateDocumentTransition(
request:DocumentWorkflowRequest
):DocumentWorkflowResult {


const validTransitions:Record<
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


const allowed =
validTransitions[
request.currentState
]
.includes(
request.requestedState
)


return {

success:allowed,

newState:
allowed
?
request.requestedState
:
undefined,

reason:
allowed
?
undefined
:
"Invalid lifecycle transition"

}

}
