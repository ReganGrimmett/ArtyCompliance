export type POAMBoardState =
| "Open"
| "In Progress"
| "Validation"
| "Completed"
| "Closed"


export interface POAMBoardItem {

id:string

state:POAMBoardState

owner:string

}


export function canMoveToValidation(
item:POAMBoardItem
){

return item.state === "In Progress"

}
