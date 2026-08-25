export interface PermissionBoundary {

owner:"Provider"|"Organization"

editable:boolean

exportable:boolean

}


export function providerContentProtected(
value:PermissionBoundary
){

return (
value.owner === "Provider" &&
!value.editable &&
!value.exportable
)

}


export function organizationContentEditable(
value:PermissionBoundary
){

return (
value.owner === "Organization" &&
value.editable
)

}
