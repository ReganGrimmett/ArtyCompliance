export type ArtifactOwnership =
 | "Provider"
 | "Organization"


export interface ArtifactOwnershipState {

 ownership:ArtifactOwnership

 protected:boolean

}


export function isProviderProtected(
 value:ArtifactOwnershipState
){

 return (
  value.ownership === "Provider" &&
  value.protected
 )

}
