export interface SSPChange {

field:string

previousValue:string

newValue:string

user:string

}


export function hasChanges(
changes:SSPChange[]
){

return changes.length > 0

}
