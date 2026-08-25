export interface Step198CompletionReadiness {

documentsComplete:boolean

artifactsComplete:boolean

evidenceComplete:boolean

sspComplete:boolean

findingsComplete:boolean

poamComplete:boolean

frameworksComplete:boolean

traceabilityComplete:boolean

apiIntegrationComplete:boolean

securityValidationComplete:boolean

}


export function isStep198Complete(
readiness:Step198CompletionReadiness
){

return (
readiness.documentsComplete &&
readiness.artifactsComplete &&
readiness.evidenceComplete &&
readiness.sspComplete &&
readiness.findingsComplete &&
readiness.poamComplete &&
readiness.frameworksComplete &&
readiness.traceabilityComplete &&
readiness.apiIntegrationComplete &&
readiness.securityValidationComplete
)

}
