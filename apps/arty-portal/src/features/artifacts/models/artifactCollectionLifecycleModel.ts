export type ArtifactCollectionState =
 | "Requested"
 | "Assigned"
 | "Collected"
 | "Reviewed"
 | "Accepted"


const transitions: Record<string, string[]> = {

 Requested:["Assigned"],

 Assigned:["Collected"],

 Collected:["Reviewed"],

 Reviewed:["Accepted"],

 Accepted:[]

}


export function canTransitionArtifactCollection(
 from:ArtifactCollectionState,
 to:ArtifactCollectionState,
){

 return transitions[from].includes(to)

}
