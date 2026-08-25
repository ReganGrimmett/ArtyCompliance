export interface AssessmentEvidenceReadiness {

assessmentId:string

requiredEvidence:number

validatedEvidence:number

missingEvidence:number

}


export function isAssessmentEvidenceReady(
readiness:AssessmentEvidenceReadiness
){

return (
readiness.requiredEvidence > 0 &&
readiness.requiredEvidence === readiness.validatedEvidence
)

}
