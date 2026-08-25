export interface FrameworkUsageMetrics {

 assessmentCount:number

 organizationCount:number

 controlCount:number

 evidenceCoverage:number

}


export function frameworkIsUsed(
 metrics:FrameworkUsageMetrics
){

 return metrics.assessmentCount > 0

}
