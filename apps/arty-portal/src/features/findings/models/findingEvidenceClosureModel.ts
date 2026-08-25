export interface FindingClosureEvidence {

evidenceAttached:boolean

validated:boolean

}


export function readyForClosure(
value:FindingClosureEvidence
){

return (
value.evidenceAttached &&
value.validated
)

}
