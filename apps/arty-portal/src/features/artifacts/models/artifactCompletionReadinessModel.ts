export interface ArtifactCompletionReadiness {

lifecycleComplete:boolean

providerProtectionComplete:boolean

collectionWorkflowComplete:boolean

evidencePackageComplete:boolean

automationComplete:boolean

tenantBoundaryComplete:boolean

}


export function isArtifactOperationallyReady(
readiness:ArtifactCompletionReadiness
){

return (
readiness.lifecycleComplete &&
readiness.providerProtectionComplete &&
readiness.collectionWorkflowComplete &&
readiness.evidencePackageComplete &&
readiness.automationComplete &&
readiness.tenantBoundaryComplete
)

}
