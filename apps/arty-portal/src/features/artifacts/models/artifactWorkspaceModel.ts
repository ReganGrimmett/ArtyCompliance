export type ArtifactWorkspaceItem = {

  id:string

  name:string

  status:string

  owner:string

  evidenceCount:number

  artifactType?:string

  lifecycleState?:string

  description?:string

  applicability?:string

  version?:string

  frameworkMappings?:string[]

  uploadReady?:boolean

  reviewState?:string

  lastUpdated?:string

  concurrencyToken?:string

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

