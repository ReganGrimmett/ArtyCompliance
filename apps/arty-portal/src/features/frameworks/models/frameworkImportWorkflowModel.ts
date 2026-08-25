export interface FrameworkImportValidation {

 duplicateFound:boolean

 hierarchyValid:boolean

 requiredFieldsValid:boolean

}


export function canImportFramework(
 validation:FrameworkImportValidation
){

 return (
  !validation.duplicateFound &&
  validation.hierarchyValid &&
  validation.requiredFieldsValid
 )

}
