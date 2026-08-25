export type EvidenceValidationState =
| "Pending"
| "Validated"
| "Rejected"
| "Needs Update"


export interface EvidenceValidation {
state:EvidenceValidationState
reviewer:string
}


export function isValidated(
validation:EvidenceValidation
){
return validation.state === "Validated"
}
