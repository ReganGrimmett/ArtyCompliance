export interface ArtifactDefinition {

 id:string

 name:string

 owner:
  | "Provider"
  | "Organization"

 version:string

 description:string

}


export function isProtectedProviderArtifact(
 artifact:ArtifactDefinition,
){

 return artifact.owner === "Provider"

}
