export type ArtifactOwnership =
| "Provider Managed"
| "Organization Managed"


export interface ArtifactOwnershipPresentation {

ownership:ArtifactOwnership

editable:boolean

exportable:boolean

}


export function isProviderProtected(
value:ArtifactOwnershipPresentation
){

return (
value.ownership === "Provider Managed" &&
!value.editable &&
!value.exportable
)

}
