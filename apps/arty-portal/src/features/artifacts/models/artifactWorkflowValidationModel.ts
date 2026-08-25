export interface ArtifactWorkflowValidation {

definitionPublished:boolean

collectionAssigned:boolean

evidenceValidated:boolean

automationCompleted:boolean

}


export function canArtifactSupportAssessment(
validation:ArtifactWorkflowValidation
){

return (
validation.definitionPublished &&
validation.collectionAssigned &&
validation.evidenceValidated
)

}


export function isAutomationComplete(
validation:ArtifactWorkflowValidation
){

return validation.automationCompleted

}
