export interface ComplianceAuthorizationContext {

tenantId:string

actorId:string

permissions:string[]

}


export function canExecuteComplianceAction(
context:ComplianceAuthorizationContext,
permission:string
){

return context.permissions.includes(
permission
)

}
