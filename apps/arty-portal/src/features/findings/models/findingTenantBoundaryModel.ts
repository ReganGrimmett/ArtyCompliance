export interface FindingTenantContext {

findingTenantId:string

requestTenantId:string

}


export function validateFindingTenant(
context:FindingTenantContext
){

return (
context.findingTenantId ===
context.requestTenantId
)

}
