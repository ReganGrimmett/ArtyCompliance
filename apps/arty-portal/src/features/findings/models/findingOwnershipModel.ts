export interface FindingOwnership {

 owner:string

 team:string

 dueDate:string

}


export function hasOwner(
 value:FindingOwnership
){

 return Boolean(value.owner)

}
