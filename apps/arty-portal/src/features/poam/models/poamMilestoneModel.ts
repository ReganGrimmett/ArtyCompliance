export interface POAMMilestone {

milestoneId:string

poamId:string

title:string

targetDate:string

status:
"Pending"
|
"InProgress"
|
"Completed"

}


export function isMilestoneComplete(
milestone:POAMMilestone
){

return (
milestone.status==="Completed"
)

}
