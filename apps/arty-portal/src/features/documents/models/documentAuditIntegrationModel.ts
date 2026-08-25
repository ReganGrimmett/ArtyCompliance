export interface DocumentAuditRequest {

tenantId:string

documentId:string

actorId:string

action:string

timestamp:string

}


export interface DocumentTenantBoundary {

tenantId:string

documentId:string

}


export function belongsToTenant(
boundary:DocumentTenantBoundary,
tenantId:string
){

return boundary.tenantId===tenantId

}
