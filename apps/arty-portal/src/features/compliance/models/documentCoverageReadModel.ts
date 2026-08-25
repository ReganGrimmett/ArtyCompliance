export interface DocumentCoverageSummary {

requirementCount:number

supportedRequirements:number

documentsNeedingReview:number

}


export function documentCoveragePercentage(
summary:DocumentCoverageSummary
){

if(summary.requirementCount===0){

return 100

}

return Math.round(
(summary.supportedRequirements /
summary.requirementCount)
*100
)

}
