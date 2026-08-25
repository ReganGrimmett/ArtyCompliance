export interface CompliancePortfolioMetrics {

documentsTotal:number

documentsNeedingReview:number

artifactsTotal:number

evidenceTotal:number

evidenceMissing:number

evidenceExpiring:number

sspCompletionPercentage:number

openFindings:number

criticalFindings:number

activeRemediations:number

frameworksInUse:number

}


export interface CompliancePortfolioHealth {

status:
"Healthy"
|
"AttentionRequired"
|
"Critical"

score:number

}


export function calculatePortfolioHealth(
metrics:CompliancePortfolioMetrics
):CompliancePortfolioHealth {

const issues =
metrics.documentsNeedingReview +
metrics.evidenceMissing +
metrics.evidenceExpiring +
metrics.openFindings


if(metrics.criticalFindings > 0){

return {
status:"Critical",
score:25
}

}


if(issues > 0){

return {
status:"AttentionRequired",
score:75
}

}


return {
status:"Healthy",
score:100
}

}
