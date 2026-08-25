export type ComplianceOwnership =
"Provider"
|
"Organization"


export interface ComplianceOwnershipContext {

owner:ComplianceOwnership

requestedBy:string

}


export function canModifyOwnedContent(
context:ComplianceOwnershipContext,
isProviderAdmin:boolean
){

if(
context.owner==="Provider"
){

return isProviderAdmin

}


return true

}
