export interface POAMRemediationPlan {

 id:string

 weakness:string

 remediation:string

 owner:string

 targetDate:string

}


export function hasRemediationOwner(
 plan:POAMRemediationPlan
){

 return Boolean(plan.owner)

}
