export type ComplianceChangeType =
"RequirementUpdated"
|
"FrameworkChanged"
|
"EvidenceExpired"
|
"DocumentUpdated"


export interface ComplianceChangeImpact {

changeType:ComplianceChangeType

objectId:string

requiresReview:boolean

}


export function requiresComplianceReview(
impact:ComplianceChangeImpact
){

return impact.requiresReview

}
