export type ArtifactLifecycleState =
 | "Draft"
 | "Published"
 | "Active"
 | "Deprecated"
 | "Archived"


export interface ArtifactLifecycle {

id:string

state:ArtifactLifecycleState

}


export function canUseArtifact(
artifact:ArtifactLifecycle
){

return artifact.state === "Active"

}
