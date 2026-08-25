export interface FindingAssignment {

findingOwner:string

remediationOwner:string

validator:string

}


export function isAssigned(
assignment:FindingAssignment
){

return Boolean(
assignment.findingOwner &&
assignment.remediationOwner &&
assignment.validator
)

}
