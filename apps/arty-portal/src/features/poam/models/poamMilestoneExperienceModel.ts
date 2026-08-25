export type MilestoneState =
| "Not Started"
| "In Progress"
| "Complete"
| "Blocked"


export interface Milestone {

name:string

state:MilestoneState

completion:number

}


export function completed(
milestone:Milestone
){

return milestone.state === "Complete"

}
