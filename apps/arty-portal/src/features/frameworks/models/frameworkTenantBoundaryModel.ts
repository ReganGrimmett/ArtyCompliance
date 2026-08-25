export interface FrameworkTenantContext {

frameworkTenantId:string

requestTenantId:string

}


export function validateFrameworkTenant(
context:FrameworkTenantContext
){

return (
context.frameworkTenantId ===
context.requestTenantId
)

}
