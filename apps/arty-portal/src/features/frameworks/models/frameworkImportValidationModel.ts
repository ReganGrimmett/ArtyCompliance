export interface FrameworkImportValidation {

controls:number

objectives:number

requirements:number

warnings:number

errors:number

}


export function importIsValid(
validation:FrameworkImportValidation
){

return validation.errors === 0

}
