export type ComplianceCommand =
"Create"
|
"Update"
|
"Approve"
|
"Publish"
|
"Archive"
|
"Close"


export interface ComplianceCommandRequest {

tenantId:string

actorId:string

objectId:string

command:ComplianceCommand

}


export function isValidComplianceCommand(
request:ComplianceCommandRequest
){

return Boolean(
request.tenantId &&
request.actorId &&
request.objectId &&
request.command
)

}
