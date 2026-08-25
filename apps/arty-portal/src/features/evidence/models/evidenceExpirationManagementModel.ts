export interface EvidenceExpiration {

expirationDate:string

}


export function hasExpiration(
value:EvidenceExpiration
){

return Boolean(value.expirationDate)

}
