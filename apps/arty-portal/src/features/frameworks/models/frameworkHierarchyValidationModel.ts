export interface FrameworkHierarchyValidation {

frameworkExists:boolean

domainsMapped:boolean

controlsMapped:boolean

requirementsMapped:boolean

objectivesMapped:boolean

}


export function isHierarchyComplete(
validation:FrameworkHierarchyValidation
){

return (
validation.frameworkExists &&
validation.domainsMapped &&
validation.controlsMapped &&
validation.requirementsMapped &&
validation.objectivesMapped
)

}
