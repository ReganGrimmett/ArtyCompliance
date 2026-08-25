export interface ClosureRequirements {

remediationComplete:boolean

evidenceAttached:boolean

validated:boolean

approved:boolean

}


export function canClose(
requirements:ClosureRequirements
){

return (
requirements.remediationComplete &&
requirements.evidenceAttached &&
requirements.validated &&
requirements.approved
)

}
