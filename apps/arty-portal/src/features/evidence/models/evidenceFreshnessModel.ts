export interface EvidenceFreshness {

evidenceId:string

createdAt:string

lastValidatedAt?:string

expirationDate?:string

}


export function isEvidenceExpired(
freshness:EvidenceFreshness,
currentDate:string
){

return Boolean(
freshness.expirationDate &&
freshness.expirationDate < currentDate
)

}
