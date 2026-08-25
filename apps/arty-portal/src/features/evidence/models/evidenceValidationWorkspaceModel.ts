export type EvidenceValidationState =
| "Valid"
| "Needs Update"
| "Rejected"


export interface EvidenceValidation {

state:EvidenceValidationState

reviewer:string

notes?:string

}


export function isValidated(
validation:EvidenceValidation
){

return validation.state === "Valid"

}
