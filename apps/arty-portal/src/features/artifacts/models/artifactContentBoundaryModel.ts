export type ArtifactContentOwner =
"Provider"
|
"Organization"


export interface ArtifactContentBoundary {

contentId:string

owner:ArtifactContentOwner

exportable:boolean

}


export function canMoveContentToOrganizationStorage(
boundary:ArtifactContentBoundary
){

return (
boundary.owner==="Organization" &&
boundary.exportable
)

}
