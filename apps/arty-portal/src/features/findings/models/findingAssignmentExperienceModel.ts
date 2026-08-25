export interface FindingAssignment {

owner:string

remediationOwner:string

validator:string

}


export function assignmentComplete(
value:FindingAssignment
){

return Boolean(
value.owner &&
value.remediationOwner &&
value.validator
)

}
