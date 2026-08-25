export interface FrameworkImportRequest {

 name:string

 source:string

 version:string

}


export function isFrameworkImportValid(
 request:FrameworkImportRequest
){

 return Boolean(
  request.name &&
  request.source &&
  request.version
 )

}
