export interface DocumentVersionRecord {

documentId:string

versionNumber:number

contentHash:string

createdBy:string

createdAt:string

immutable:boolean

}


export function isImmutableVersion(
version:DocumentVersionRecord
){

return version.immutable

}
