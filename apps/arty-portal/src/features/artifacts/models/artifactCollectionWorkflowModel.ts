export type ArtifactCollectionStatus =
 | "Requested"
 | "Assigned"
 | "Collected"
 | "Reviewed"
 | "Accepted"


export interface ArtifactCollectionWorkflow {

 artifactId:string

 status:ArtifactCollectionStatus

 assignedTo?:string

}


export function canReviewCollection(
 state:ArtifactCollectionWorkflow,
){

 return state.status === "Collected"

}
