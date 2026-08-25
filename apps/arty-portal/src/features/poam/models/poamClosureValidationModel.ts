export interface POAMClosureValidation {

milestonesComplete:boolean

evidenceValidated:boolean

approvalReceived:boolean

}


export function canFinalizePOAM(
validation:POAMClosureValidation
){

return (
validation.milestonesComplete &&
validation.evidenceValidated &&
validation.approvalReceived
)

}
