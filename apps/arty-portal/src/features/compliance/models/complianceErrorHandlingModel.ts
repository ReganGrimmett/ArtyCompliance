export type ComplianceErrorType =
"Unauthorized"
|
"TenantMismatch"
|
"ValidationFailure"
|
"Conflict"


export interface ComplianceError {

type:ComplianceErrorType

message:string

}


export function isSecurityError(
error:ComplianceError
){

return (
error.type==="Unauthorized" ||
error.type==="TenantMismatch"
)

}
