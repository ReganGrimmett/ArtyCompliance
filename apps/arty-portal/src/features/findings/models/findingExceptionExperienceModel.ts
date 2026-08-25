export type ExceptionState =
| "Requested"
| "Under Review"
| "Approved"
| "Expired"
| "Closed"


export function isApproved(
state:ExceptionState
){

return state === "Approved"

}
