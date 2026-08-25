export interface EvidenceValidation {

evidenceId:string

reviewerId:string

approved:boolean

comments?:string

}


export function isEvidenceValidated(
validation:EvidenceValidation
){

return validation.approved

}
