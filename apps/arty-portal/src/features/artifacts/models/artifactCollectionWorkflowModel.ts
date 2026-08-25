export type ArtifactCollectionState =
"NotRequested"
|
"Requested"
|
"InProgress"
|
"Submitted"
|
"Validated"


export interface ArtifactCollection {

artifactId:string

assessmentId:string

state:ArtifactCollectionState

assignedTo?:string

}


export function canCollectArtifact(
state:ArtifactCollectionState
){

return (
state==="Requested" ||
state==="InProgress"
)

}
