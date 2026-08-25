export interface POAMClosureValidation {

remediationComplete:boolean

evidenceValidated:boolean

reviewApproved:boolean

}


export function readyForClosure(
value:POAMClosureValidation
){

return (
value.remediationComplete &&
value.evidenceValidated &&
value.reviewApproved
)

}
