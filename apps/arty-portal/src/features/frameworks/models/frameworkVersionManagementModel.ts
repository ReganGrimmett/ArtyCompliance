export interface FrameworkVersion {

 version:string

 author:string

 created:string

 status:
 | "Draft"
 | "Published"
 | "Archived"

}


export function isPublishedVersion(
 version:FrameworkVersion
){

 return version.status === "Published"

}
