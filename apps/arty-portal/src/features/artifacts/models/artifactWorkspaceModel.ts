export interface ArtifactWorkspaceState {

 artifactId:string

 name:string

 ownership:
  | "Provider"
  | "Organization"

 status:string

 version:string

}


export function isProviderArtifact(
 artifact:ArtifactWorkspaceState,
){

 return artifact.ownership === "Provider"

}
