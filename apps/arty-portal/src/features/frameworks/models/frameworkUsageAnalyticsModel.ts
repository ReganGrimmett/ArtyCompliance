export interface FrameworkUsageAnalytics {

organizations:number

assessments:number

requirements:number

evidenceCoverage:number

artifactCoverage:number

}


export function hasFrameworkAdoption(
analytics:FrameworkUsageAnalytics
){

return analytics.assessments > 0

}
