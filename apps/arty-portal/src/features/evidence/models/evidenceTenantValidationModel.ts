export interface EvidenceTenantContext {

evidenceTenantId:string

requestTenantId:string

}


export function validateEvidenceTenant(
context:EvidenceTenantContext
){

return (
context.evidenceTenantId ===
context.requestTenantId
)

}
