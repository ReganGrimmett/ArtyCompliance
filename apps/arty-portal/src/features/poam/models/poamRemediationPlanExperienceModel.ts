export interface RemediationPlan {

rootCause:string

correctiveAction:string

owner:string

targetDate:string

}


export function hasPlan(
plan:RemediationPlan
){

return (
plan.rootCause.length > 0 &&
plan.correctiveAction.length > 0
)

}
