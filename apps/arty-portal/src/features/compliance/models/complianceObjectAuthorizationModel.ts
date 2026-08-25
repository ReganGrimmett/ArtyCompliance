export interface ObjectAuthorizationContext {

actorId:string

tenantId:string

objectTenantId:string

permissions:string[]

}


export function canAccessComplianceObject(
context:ObjectAuthorizationContext,
requiredPermission:string
){

return (
context.tenantId === context.objectTenantId &&
context.permissions.includes(requiredPermission)
)

}
