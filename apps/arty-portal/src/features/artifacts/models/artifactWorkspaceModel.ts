export type ArtifactWorkspaceItem = {

id:string

name:string

status:string

owner:string

evidenceCount:number

}


export function isProviderArtifact(
artifact:{
artifactId?:string
name?:string
ownership?:string
status?:string
version?:string
}
){

return artifact.ownership === "Provider"

}