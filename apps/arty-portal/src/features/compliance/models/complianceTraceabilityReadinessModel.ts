export interface ComplianceTraceabilityReadiness {

frameworkConnected:boolean

requirementsConnected:boolean

artifactsConnected:boolean

evidenceConnected:boolean

documentsConnected:boolean

assessmentsConnected:boolean

findingsConnected:boolean

poamConnected:boolean

historicalTrackingComplete:boolean

tenantIsolationComplete:boolean

}


export function isTraceabilityOperationallyReady(
readiness:ComplianceTraceabilityReadiness
){

return (
readiness.frameworkConnected &&
readiness.requirementsConnected &&
readiness.artifactsConnected &&
readiness.evidenceConnected &&
readiness.documentsConnected &&
readiness.assessmentsConnected &&
readiness.findingsConnected &&
readiness.poamConnected &&
readiness.historicalTrackingComplete &&
readiness.tenantIsolationComplete
)

}
