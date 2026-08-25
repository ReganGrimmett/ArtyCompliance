export interface ComplianceOperationsSummary {

pendingDocumentReviews:number

pendingEvidenceRequests:number

validationQueue:number

openFindings:number

remediationItems:number

}


export function getOperationalLoad(
summary:ComplianceOperationsSummary
){

return (
summary.pendingDocumentReviews +
summary.pendingEvidenceRequests +
summary.validationQueue +
summary.openFindings +
summary.remediationItems
)

}
