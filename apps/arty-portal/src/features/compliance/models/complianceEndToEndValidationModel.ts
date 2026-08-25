export interface ComplianceOperationValidation {

authenticated:boolean

authorized:boolean

tenantValid:boolean

operationCompleted:boolean

auditRecorded:boolean

}


export function isOperationValid(
validation:ComplianceOperationValidation
){

return (
validation.authenticated &&
validation.authorized &&
validation.tenantValid &&
validation.operationCompleted &&
validation.auditRecorded
)

}
