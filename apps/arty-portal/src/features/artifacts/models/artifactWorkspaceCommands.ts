import {
  createArtifactDefinition,
  retireArtifactDefinition,
} from "../../../services/api/artifactDefinitions"

export async function createArtifactWorkspaceDefinition(
  organizationId:string,
  request:unknown,
){
  return createArtifactDefinition(
    organizationId,
    request as any,
  )
}


export type ArtifactWorkspaceUploadRequest = {

  organizationId:string

  artifactDefinitionId:string

  file:File

  version:string

  notes:string

}


export type ArtifactWorkspaceUploadResult = {

  uploadSessionRequired:boolean

  artifactDefinitionId:string

  fileName:string

  version:string

  notes:string

}



export async function createArtifactWorkspaceArtifact(
  input?:ArtifactWorkspaceUploadRequest,
):Promise<ArtifactWorkspaceUploadResult>{

  if (!input) {

    return {
      uploadSessionRequired:true,
      artifactDefinitionId:"",
      fileName:"",
      version:"",
      notes:"",
    }

  }


  return {

    uploadSessionRequired:true,

    artifactDefinitionId:
      input.artifactDefinitionId,

    fileName:
      input.file.name,

    version:
      input.version,

    notes:
      input.notes,

  }

}


export async function retireArtifactWorkspaceDefinition(
  organizationId:string,
  definitionId:string,
  concurrencyToken:string,
){
  return retireArtifactDefinition(
    organizationId,
    definitionId,
    concurrencyToken,
  )
}









export async function updateArtifactWorkspaceDefinition(
  organizationId:string,
  definitionId:string,
  concurrencyToken:string,
  draft:unknown,
){

  const {
    saveArtifactDefinitionDraft,
  } = await import(
    "../../../services/api/artifactDefinitions"
  )


  return saveArtifactDefinitionDraft(
    organizationId,
    definitionId,
    concurrencyToken,
    draft as any,
  )

}



export async function deleteArtifactWorkspaceDefinition(
  organizationId:string,
  definitionId:string,
  concurrencyToken:string,
){

  const {
    retireArtifactDefinition,
  } = await import(
    "../../../services/api/artifactDefinitions"
  )


  return retireArtifactDefinition(
    organizationId,
    definitionId,
    concurrencyToken,
  )

}
