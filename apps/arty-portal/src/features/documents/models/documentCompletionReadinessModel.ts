export interface DocumentCompletionReadiness {

lifecycleComplete:boolean

governanceComplete:boolean

auditComplete:boolean

tenantIsolationComplete:boolean

apiContractsComplete:boolean

}


export function isDocumentOperationallyReady(
readiness:DocumentCompletionReadiness
){

return (
readiness.lifecycleComplete &&
readiness.governanceComplete &&
readiness.auditComplete &&
readiness.tenantIsolationComplete &&
readiness.apiContractsComplete
)

}
