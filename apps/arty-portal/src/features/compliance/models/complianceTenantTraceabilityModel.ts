export interface ComplianceTenantContext {

sourceTenantId:string

requestTenantId:string

}


export function validateComplianceTenant(
context:ComplianceTenantContext
){

return (
context.sourceTenantId ===
context.requestTenantId
)

}
