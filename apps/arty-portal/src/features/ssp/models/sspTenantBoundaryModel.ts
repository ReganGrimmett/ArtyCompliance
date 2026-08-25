export interface SSPTenantContext {

sspTenantId:string

requestTenantId:string

}


export function validateSSPTenant(
context:SSPTenantContext
){

return (
context.sspTenantId ===
context.requestTenantId
)

}
