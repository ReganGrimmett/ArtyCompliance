export type POAMState =
| "Open"
| "In Progress"
| "Validation"
| "Completed"
| "Closed"


export interface POAMItem {

id:string

state:POAMState

owner:string

dueDate:string

}


export function canClose(
item:POAMItem
){

return item.state === "Completed"

}
