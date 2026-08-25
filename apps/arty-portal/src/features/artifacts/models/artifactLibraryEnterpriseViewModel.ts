export interface ArtifactLibraryItem {

id:string

name:string

owner:string

version:string

status:string

evidenceCount:number

}


export function hasEvidence(
artifact:ArtifactLibraryItem
){

return artifact.evidenceCount > 0

}
