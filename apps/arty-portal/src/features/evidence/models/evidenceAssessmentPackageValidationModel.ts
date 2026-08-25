export interface EvidenceAssessmentPackage {

assessmentId:string

requiredEvidence:number

validatedEvidence:number

}


export function isPackageAssessmentReady(
pkg:EvidenceAssessmentPackage
){

return (
pkg.requiredEvidence ===
pkg.validatedEvidence
)

}
