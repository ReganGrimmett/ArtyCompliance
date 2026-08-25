export interface POAMCompletionReadiness {

lifecycleComplete:boolean

milestonesComplete:boolean

riskVisibilityComplete:boolean

closureWorkflowComplete:boolean

evidenceIntegrationComplete:boolean

tenantIsolationComplete:boolean

}


export function isPOAMOperationallyReady(
readiness:POAMCompletionReadiness
){

return (
readiness.lifecycleComplete &&
readiness.milestonesComplete &&
readiness.riskVisibilityComplete &&
readiness.closureWorkflowComplete &&
readiness.evidenceIntegrationComplete &&
readiness.tenantIsolationComplete
)

}
