export interface FrameworkImportValidation {

sourceProvided:boolean

versionProvided:boolean

duplicateChecked:boolean

validationPassed:boolean

}


export function canCompleteFrameworkImport(
validation:FrameworkImportValidation
){

return (
validation.sourceProvided &&
validation.versionProvided &&
validation.duplicateChecked &&
validation.validationPassed
)

}
