export interface EvidenceHealthMetrics {

missing:number

weak:number

expiring:number

reviewRequired:number

}


export function hasEvidenceRisk(
metrics:EvidenceHealthMetrics
){

return (
metrics.missing > 0 ||
metrics.weak > 0 ||
metrics.expiring > 0 ||
metrics.reviewRequired > 0
)

}
