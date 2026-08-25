export interface EvidenceLibraryItem {

id:string

name:string

artifact:string

owner:string

status:string

expirationDate?:string

}


export function requiresAttention(
evidence:EvidenceLibraryItem
){

return (
evidence.status !== "Validated"
)

}
