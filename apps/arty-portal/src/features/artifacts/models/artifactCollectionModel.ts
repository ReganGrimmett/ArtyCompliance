export interface ArtifactCollectionState {

 id:string

 artifactId:string

 assessmentId?:string

 owner?:string

 status:
  | "Requested"
  | "Collected"
  | "Reviewed"

}


export function isCollected(
 collection:ArtifactCollectionState,
){

 return collection.status === "Collected"

}
