export interface SSPCompletionReadiness {

lifecycleComplete:boolean

sectionManagementComplete:boolean

versioningComplete:boolean

traceabilityComplete:boolean

governanceComplete:boolean

tenantIsolationComplete:boolean

}


export function isSSPOperationallyReady(
readiness:SSPCompletionReadiness
){

return (
readiness.lifecycleComplete &&
readiness.sectionManagementComplete &&
readiness.versioningComplete &&
readiness.traceabilityComplete &&
readiness.governanceComplete &&
readiness.tenantIsolationComplete
)

}
