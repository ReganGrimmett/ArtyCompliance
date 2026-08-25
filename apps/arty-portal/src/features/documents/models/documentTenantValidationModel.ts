export interface DocumentTenantContext {

documentTenantId:string

requestTenantId:string

}


export function validateDocumentTenant(
context:DocumentTenantContext
){

return (
context.documentTenantId ===
context.requestTenantId
)

}
