export interface ArtifactVersion {

artifactId:string

versionNumber:number

createdBy:string

createdAt:string

immutable:boolean

}


export function isArtifactVersionImmutable(
version:ArtifactVersion
){

return version.immutable

}
