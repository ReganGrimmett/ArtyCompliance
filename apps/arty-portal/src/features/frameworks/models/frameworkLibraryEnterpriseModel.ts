export interface FrameworkLibraryItem {

id:string

name:string

version:string

status:string

requirements:number

assessments:number

}


export function hasUsage(
framework:FrameworkLibraryItem
){

return framework.assessments > 0

}
