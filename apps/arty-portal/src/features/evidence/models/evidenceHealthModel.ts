export interface EvidenceHealth {
missing:number
weak:number
expiring:number
reviewRequired:number
}


export function requiresAttention(
health:EvidenceHealth
){
return (
health.missing > 0 ||
health.weak > 0 ||
health.expiring > 0 ||
health.reviewRequired > 0
)
}
