export interface RemediationPlan {

findingId:string

description:string

ownerId:string

targetDate:string

status:
"Planned"
|
"InProgress"
|
"Completed"

}


export function isRemediationComplete(
plan:RemediationPlan
){

return (
plan.status==="Completed"
)

}
