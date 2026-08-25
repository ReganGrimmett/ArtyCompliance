export interface ComplianceIntegrationReadiness {

workspaceQueriesComplete:boolean

workspaceMutationsComplete:boolean

authorizationComplete:boolean

tenantIsolationComplete:boolean

auditIntegrationComplete:boolean

relationshipOperationsComplete:boolean

errorHandlingComplete:boolean

}


export function isComplianceIntegrationReady(
readiness:ComplianceIntegrationReadiness
){

return (
readiness.workspaceQueriesComplete &&
readiness.workspaceMutationsComplete &&
readiness.authorizationComplete &&
readiness.tenantIsolationComplete &&
readiness.auditIntegrationComplete &&
readiness.relationshipOperationsComplete &&
readiness.errorHandlingComplete
)

}
