export interface ComplianceReadRequest {

tenantId:string

workspace:string

objectId?:string

}


export interface ComplianceReadResponse {

success:boolean

records:number

}


export function isReadSuccessful(
response:ComplianceReadResponse
){

return response.success

}
