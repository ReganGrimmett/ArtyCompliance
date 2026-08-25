export interface RemediationPlan {

rootCause:string

correctiveAction:string

owner:string

targetDate:string

}


export function hasRemediationPlan(
plan:RemediationPlan
){

return Boolean(
plan.rootCause &&
plan.correctiveAction &&
plan.owner
)

}
