export type POAMColumn =
| "Open"
| "In Progress"
| "Validation"
| "Completed"
| "Closed"


export interface POAMCard {

id:string

column:POAMColumn

owner:string

}


export function isClosed(
card:POAMCard
){

return card.column === "Closed"

}
