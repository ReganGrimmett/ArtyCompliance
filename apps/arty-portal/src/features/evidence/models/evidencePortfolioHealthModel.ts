export interface EvidencePortfolioHealth {

missing:number

expired:number

needsReview:number

}


export function hasEvidenceRisk(
health:EvidencePortfolioHealth
){

return (
health.missing > 0 ||
health.expired > 0 ||
health.needsReview > 0
)

}
