export interface DocumentVersionRecord {

 version:string

 author:string

 created:string

 summary:string

}


export function latestVersion(
 versions:DocumentVersionRecord[]
){

 return versions.at(-1)

}
