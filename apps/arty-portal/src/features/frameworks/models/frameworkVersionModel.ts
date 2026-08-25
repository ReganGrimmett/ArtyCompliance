export interface FrameworkVersion {

 version:string

 createdBy:string

 createdAt:string

 changeSummary:string

}


export function latestFrameworkVersion(
 versions:FrameworkVersion[],
){

 return versions.at(-1)

}
