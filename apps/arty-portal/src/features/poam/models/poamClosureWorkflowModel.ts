export type POAMState =
 | "Open"
 | "In Progress"
 | "Validation"
 | "Completed"
 | "Closed"


export interface POAMClosure {

 state:POAMState

 evidenceAttached:boolean

 validated:boolean

}


export function canClosePOAM(
 value:POAMClosure
){

 return (
  value.state === "Completed" &&
  value.evidenceAttached &&
  value.validated
 )

}
