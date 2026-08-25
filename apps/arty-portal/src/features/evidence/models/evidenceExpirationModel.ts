export interface EvidenceExpiration {
expirationDate:string
}

export function hasExpiration(
value:EvidenceExpiration
){
return value.expirationDate.length > 0
}
