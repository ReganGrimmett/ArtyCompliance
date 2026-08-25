export interface FrameworkAnalytics {

organizations:number

assessments:number

requirementsMapped:number

evidenceCoverage:number

artifactCoverage:number

}


export function hasAdoption(
analytics:FrameworkAnalytics
){

return analytics.assessments > 0

}
