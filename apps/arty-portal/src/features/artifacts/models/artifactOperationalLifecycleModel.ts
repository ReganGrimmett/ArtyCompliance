export type ArtifactLifecycleState =
"Draft"
|
"Published"
|
"Deprecated"
|
"Archived"


export interface ArtifactLifecycle {

artifactId:string

state:ArtifactLifecycleState

version:number

providerOwned:boolean

}


export function canTransitionArtifact(
current:ArtifactLifecycleState,
next:ArtifactLifecycleState
){

const transitions:Record<
ArtifactLifecycleState,
ArtifactLifecycleState[]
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
