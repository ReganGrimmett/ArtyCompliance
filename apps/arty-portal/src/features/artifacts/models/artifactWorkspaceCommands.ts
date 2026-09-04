import {
  createArtifactDefinition,
  saveArtifactDefinitionDraft,
  retireArtifactDefinition,
} from "../../../services/api/artifactDefinitions"

export async function createArtifactWorkspaceDefinition(
  organizationId:string,
  request:any,
){

  const registry =
    await createArtifactDefinition(
      organizationId,
      {
        key:
          request.name
            .toLowerCase()
            .replace(/[^a-z0-9]+/g,"-")
            .replace(/^-|-$/g,""),

        sourceType:
          "Customer",

        sourceOrganizationId:
          organizationId,
      },
    )


  await saveArtifactDefinitionDraft(
    organizationId,
    registry.id,
    registry.concurrencyToken,
    request,
  )


  return registry

}

export type ArtifactWorkspaceUploadRequest = {

  organizationId:string

  artifactDefinitionId:string

  file:File

  notes:string

}


export type ArtifactUploadIntentRequest = {

  organizationId:string

  artifactDefinitionId:string

  fileName:string

  contentType:string

  fileSize:number

  notes:string

}


export type ArtifactUploadIntentResult = {

  uploadSessionRequired?:boolean

  artifactDefinitionId?:string

  fileName?:string

  uploadIntentId:string

  uploadUrl:string | null

  expiresAtUtc:string

  artifactId:string | null

  artifactVersionId:string | null

  state:
    | "PendingUpload"
    | "Uploading"
    | "Scanning"
    | "Trusted"
    | "Rejected"

}


export async function createArtifactUploadIntent(
  input:ArtifactUploadIntentRequest,
):Promise<ArtifactUploadIntentResult>{

  void input

  /*
   * Temporary command boundary.
   *
   * The API implementation will connect this
   * contract to:
   *
   * upload authorization
   * target storage resolution
   * quarantine creation
   * scan workflow
   * artifact registration
   *
   */

  return {

    uploadIntentId:
      crypto.randomUUID(),

    uploadUrl:null,

    expiresAtUtc:
      new Date(
        Date.now() + 15 * 60 * 1000,
      ).toISOString(),

    artifactId:null,

    artifactVersionId:null,

    state:"PendingUpload",

  }

}


export async function createArtifactWorkspaceArtifact(
  input?:ArtifactWorkspaceUploadRequest,
){

  if(!input){

    return {
      uploadSessionRequired:true,
      artifactDefinitionId:"",
      fileName:"",
      uploadIntentId:"",
      uploadUrl:null,
      expiresAtUtc:"",
      artifactId:null,
      artifactVersionId:null,
      state:"PendingUpload",
    }

  }


  return createArtifactUploadIntent({

    organizationId:
      input.organizationId,

    artifactDefinitionId:
      input.artifactDefinitionId,

    fileName:
      input.file.name,

    contentType:
      input.file.type,

    fileSize:
      input.file.size,

    notes:
      input.notes,

  })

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

