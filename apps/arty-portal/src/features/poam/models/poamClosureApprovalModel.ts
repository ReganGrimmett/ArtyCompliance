export interface POAMClosureApproval {

poamId:string

reviewerId:string

approved:boolean

comments?:string

}


export function canClosePOAM(
approval:POAMClosureApproval
){

return approval.approved

}
