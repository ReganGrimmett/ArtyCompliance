export interface POAMItem {

 id:string

 findingId:string

 owner:string

 dueDate:string

 status:
  | "Open"
  | "In Progress"
  | "Closed"

}


export function isPOAMClosed(
 item:POAMItem,
){

 return item.status === "Closed"

}
