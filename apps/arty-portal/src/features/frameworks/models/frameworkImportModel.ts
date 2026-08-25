export interface FrameworkImportRequest {

frameworkName:string

source:string

version:string

importedBy:string

}


export interface FrameworkImportResult {

success:boolean

frameworkId?:string

error?:string

}


export function isValidFrameworkImport(
request:FrameworkImportRequest
){

return Boolean(
request.frameworkName &&
request.version &&
request.source
)

}
