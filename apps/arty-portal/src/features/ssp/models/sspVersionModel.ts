export interface SSPVersion {

 version:string

 createdBy:string

 createdAt:string

 changeSummary:string

}


export function getLatestSSPVersion(
 versions:SSPVersion[],
){

 return versions.at(-1)

}
