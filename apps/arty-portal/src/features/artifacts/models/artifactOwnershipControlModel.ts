export type ArtifactOwnership =
| "Provider"
| "Organization"

export interface ArtifactOwnershipControl {
ownership:ArtifactOwnership
editable:boolean
exportable:boolean
}

export function isProtectedArtifact(
value:ArtifactOwnershipControl
){
return (
value.ownership === "Provider" &&
!value.editable &&
!value.exportable
)
}
