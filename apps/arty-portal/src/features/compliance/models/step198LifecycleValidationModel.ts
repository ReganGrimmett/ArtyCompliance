export interface ComplianceLifecycleValidation {

requirementsConnected:boolean

documentationConnected:boolean

evidenceConnected:boolean

assessmentConnected:boolean

findingConnected:boolean

remediationConnected:boolean

}


export function isComplianceLifecycleComplete(
validation:ComplianceLifecycleValidation
){

return (
validation.requirementsConnected &&
validation.documentationConnected &&
validation.evidenceConnected &&
validation.assessmentConnected &&
validation.findingConnected &&
validation.remediationConnected
)

}
