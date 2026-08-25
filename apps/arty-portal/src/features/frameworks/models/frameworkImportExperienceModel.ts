export interface FrameworkImportResult {

controls:number

objectives:number

requirements:number

warnings:number

errors:number

}


export function importSuccessful(
result:FrameworkImportResult
){

return result.errors === 0

}
