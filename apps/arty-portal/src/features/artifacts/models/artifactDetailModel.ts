export interface ArtifactDetail {

 id:string

 name:string

 description:string

 ownerType:
  | "Provider"
  | "Organization"

 version:string

 frameworkMappings:number

 assessmentMappings:number

}


export function isOrganizationOwnedArtifact(
 artifact:ArtifactDetail,
){

 return artifact.ownerType === "Organization"

}
