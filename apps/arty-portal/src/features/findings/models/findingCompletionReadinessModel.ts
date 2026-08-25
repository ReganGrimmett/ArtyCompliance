export interface FindingCompletionReadiness {

lifecycleComplete:boolean

riskComplete:boolean

ownershipComplete:boolean

remediationComplete:boolean

evidenceComplete:boolean

tenantIsolationComplete:boolean

}


export function isFindingOperationallyReady(
readiness:FindingCompletionReadiness
){

return (
readiness.lifecycleComplete &&
readiness.riskComplete &&
readiness.ownershipComplete &&
readiness.remediationComplete &&
readiness.evidenceComplete &&
readiness.tenantIsolationComplete
)

}
