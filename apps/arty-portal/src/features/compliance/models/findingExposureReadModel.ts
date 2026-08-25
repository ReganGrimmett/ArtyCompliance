export interface FindingExposureSummary {

openFindings:number

highRiskFindings:number

criticalFindings:number

}


export function hasFindingExposure(
summary:FindingExposureSummary
){

return (
summary.openFindings > 0 ||
summary.highRiskFindings > 0 ||
summary.criticalFindings > 0
)

}
