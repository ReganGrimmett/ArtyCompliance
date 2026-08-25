export type ComplianceOwner =
| "Provider"
| "Organization"


export interface CompliancePermissionBoundary {

owner:ComplianceOwner

editable:boolean

exportable:boolean

}


export function providerContentProtected(
value:CompliancePermissionBoundary
){

return (
value.owner === "Provider" &&
!value.editable &&
!value.exportable
)

}
