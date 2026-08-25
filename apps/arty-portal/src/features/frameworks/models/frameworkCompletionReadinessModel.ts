export interface FrameworkCompletionReadiness {

lifecycleComplete:boolean

hierarchyComplete:boolean

importComplete:boolean

mappingComplete:boolean

versioningComplete:boolean

usageTrackingComplete:boolean

tenantIsolationComplete:boolean

}


export function isFrameworkOperationallyReady(
readiness:FrameworkCompletionReadiness
){

return (
readiness.lifecycleComplete &&
readiness.hierarchyComplete &&
readiness.importComplete &&
readiness.mappingComplete &&
readiness.versioningComplete &&
readiness.usageTrackingComplete &&
readiness.tenantIsolationComplete
)

}
