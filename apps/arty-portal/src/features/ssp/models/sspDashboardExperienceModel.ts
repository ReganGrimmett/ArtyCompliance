export interface SSPDashboardMetrics {

completion:number

requirementsCovered:number

objectivesCovered:number

evidenceLinked:number

}


export function isReadyForAssessment(
metrics:SSPDashboardMetrics
){

return (
metrics.completion === 100 &&
metrics.evidenceLinked > 0
)

}
