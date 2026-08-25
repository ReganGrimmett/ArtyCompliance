export interface POAMClosureApproval {

remediationComplete:boolean

evidenceAttached:boolean

validated:boolean

approved:boolean

}


export function canClosePOAM(
closure:POAMClosureApproval
){

return (
closure.remediationComplete &&
closure.evidenceAttached &&
closure.validated &&
closure.approved
)

}
