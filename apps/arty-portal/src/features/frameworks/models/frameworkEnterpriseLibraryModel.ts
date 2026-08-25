export interface FrameworkLibraryItem {

 id:string

 name:string

 version:string

 owner:string

 status:
 | "Draft"
 | "Published"
 | "Archived"

 requirementCount:number

 assessmentCount:number

}


export function frameworkHasUsage(
 framework:FrameworkLibraryItem
){

 return framework.assessmentCount > 0

}
