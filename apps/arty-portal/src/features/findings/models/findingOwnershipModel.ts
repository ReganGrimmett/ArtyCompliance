export interface FindingOwnerAssignment {

findingId:string

ownerId:string

assignedAt:string

}


export function hasFindingOwner(
assignment:FindingOwnerAssignment
){

return Boolean(
assignment.ownerId
)

}
