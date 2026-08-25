export interface EvidenceCompletionReadiness {

lifecycleComplete:boolean

validationComplete:boolean

historyComplete:boolean

assessmentIntegrationComplete:boolean

ownershipComplete:boolean

tenantIsolationComplete:boolean

}


export function isEvidenceOperationallyReady(
readiness:EvidenceCompletionReadiness
){

return (
readiness.lifecycleComplete &&
readiness.validationComplete &&
readiness.historyComplete &&
readiness.assessmentIntegrationComplete &&
readiness.ownershipComplete &&
readiness.tenantIsolationComplete
)

}
