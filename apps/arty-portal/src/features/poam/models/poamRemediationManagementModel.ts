export interface RemediationPlan {

rootCause:string

correctiveAction:string

owner:string

targetDate:string

}


export function hasCorrectiveAction(
plan:RemediationPlan
){

return Boolean(
plan.correctiveAction
)

}
