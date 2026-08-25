export interface ComplianceWorkspaceHealth {

documentsNeedingReview:number

missingEvidence:number

expiredEvidence:number

openFindings:number

unresolvedRemediation:number

}


export function hasComplianceRisk(
health:ComplianceWorkspaceHealth
){

return (
health.documentsNeedingReview > 0 ||
health.missingEvidence > 0 ||
health.expiredEvidence > 0 ||
health.openFindings > 0 ||
health.unresolvedRemediation > 0
)

}
