export interface ComplianceMutationRequest {

tenantId:string

actorId:string

workspace:string

objectId:string

operation:string

}


export interface ComplianceMutationResponse {

success:boolean

auditCreated:boolean

}


export function isMutationSuccessful(
response:ComplianceMutationResponse
){

return (
response.success &&
response.auditCreated
)

}
