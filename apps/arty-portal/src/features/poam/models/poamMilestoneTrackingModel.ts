export type MilestoneStatus =
| "Not Started"
| "In Progress"
| "Complete"
| "Blocked"


export interface POAMMilestone {

name:string

status:MilestoneStatus

completion:number

}


export function milestoneCompleted(
milestone:POAMMilestone
){

return milestone.status === "Complete"

}
