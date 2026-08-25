export type OwnershipBoundary =
| "Provider"
| "Organization"


export interface ComplianceOwnership {

owner:OwnershipBoundary

editable:boolean

exportable:boolean

}


export function isProviderProtected(
value:ComplianceOwnership
){

return (
value.owner === "Provider" &&
!value.editable &&
!value.exportable
)

}
