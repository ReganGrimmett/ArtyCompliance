export interface DocumentVersion {

version:string

createdBy:string

createdDate:string

}


export function hasVersion(
value:DocumentVersion
){

return value.version.length > 0

}
