export type FrameworkCreationState =
| "Metadata"
| "Structure"
| "Requirements"
| "Validation"
| "Published"


export interface FrameworkCreationWizard {

name:string

version:string

state:FrameworkCreationState

}


export function canPublishFramework(
framework:FrameworkCreationWizard
){

return framework.state === "Validation"

}
