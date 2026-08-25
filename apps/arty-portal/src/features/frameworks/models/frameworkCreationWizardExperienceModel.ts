export type FrameworkCreationStep =
| "Metadata"
| "Structure"
| "Requirements"
| "Validation"
| "Publish"


export interface FrameworkCreationWizard {

name:string

version:string

step:FrameworkCreationStep

}


export function canPublish(
wizard:FrameworkCreationWizard
){

return wizard.step === "Validation"

}
