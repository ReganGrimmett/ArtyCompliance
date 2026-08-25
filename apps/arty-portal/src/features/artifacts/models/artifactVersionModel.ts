export interface ArtifactVersion {

 version:string

 createdBy:string

 createdAt:string

 changeSummary:string

}


export function latestArtifactVersion(
 versions:ArtifactVersion[],
){

 return versions.at(-1)

}
