import {
 createArtifactDefinition,
 saveArtifactDefinitionDraft,
 retireArtifactDefinition,
 deleteArtifactDefinition,
} from "../../../services/api/artifactDefinitions"

import type {
 ArtifactDefinitionDraft,
} from "../../../services/api/artifactDefinitions"


type ArtifactWorkspaceMinimalDraft =
 Pick<
  ArtifactDefinitionDraft,
  "name"
 >


type ArtifactWorkspaceRegistryCreateRequest = {

 key:string

 sourceType?:string

 sourceOrganizationId?:string | null

}


type ArtifactWorkspaceNestedDraftCreateRequest = {

 key?:string

 sourceType?:string

 sourceOrganizationId?:string | null

 draft:
  ArtifactDefinitionDraft |
  ArtifactWorkspaceMinimalDraft

}


export type ArtifactWorkspaceDefinitionRequest =
 ArtifactDefinitionDraft |
 ArtifactWorkspaceRegistryCreateRequest |
 ArtifactWorkspaceNestedDraftCreateRequest


function createArtifactWorkspaceKey(
 value:string,
){

 const key =
  value
   .trim()
   .toLowerCase()
   .replace(
    /[^a-z0-9]+/g,
    "-",
   )
   .replace(
    /^-|-$/g,
    "",
   )


 if(!key){

  throw new Error(
   "Artifact definition requires a valid name or key.",
  )

 }


 return key

}


function isCompleteArtifactDefinitionDraft(
 draft:
  ArtifactDefinitionDraft |
  ArtifactWorkspaceMinimalDraft,
):draft is ArtifactDefinitionDraft {

 return "artifactType" in draft

}


export async function createArtifactWorkspaceDefinition(
 organizationId:string,
 request:ArtifactWorkspaceDefinitionRequest,
){

 if(!organizationId.trim()){

  throw new Error(
   "Organization context is required.",
  )

 }


 const requestedKey =
  "key" in request
   ? request.key
   : undefined


 const requestName =
  "name" in request
   ? request.name
   :
  "draft" in request
   ? request.draft.name
   : requestedKey


 if(
  !requestedKey?.trim() &&
  !requestName?.trim()
 ){

  throw new Error(
   "Artifact definition requires a name or key.",
  )

 }


 let draft:
  ArtifactDefinitionDraft |
  undefined


 if("name" in request){

  draft =
   request

 }
 else if("draft" in request){

  if(
   !isCompleteArtifactDefinitionDraft(
    request.draft,
   )
  ){

   throw new Error(
    "Artifact definition draft is incomplete.",
   )

  }


  draft =
   request.draft

 }


 const registry =
  await createArtifactDefinition(
   organizationId,
   {
    key:
     requestedKey?.trim() ||
     createArtifactWorkspaceKey(
      requestName!,
     ),

    sourceType:
     "sourceType" in request
      ? request.sourceType ??
        "Customer"
      : "Customer",

    sourceOrganizationId:
     "sourceOrganizationId" in request
      ? request.sourceOrganizationId ??
        organizationId
      : organizationId,
   },
  )


 if(draft){

  await saveArtifactDefinitionDraft(
   organizationId,
   registry.id,
   registry.concurrencyToken,
   draft,
  )

 }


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

    uploadSessionRequired:true,

    artifactDefinitionId:
      input.artifactDefinitionId,

    fileName:
      input.fileName,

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
  draft:ArtifactDefinitionDraft,
){

  return saveArtifactDefinitionDraft(
    organizationId,
    definitionId,
    concurrencyToken,
    draft,
  )

}



export async function deleteArtifactWorkspaceDefinition(
  organizationId:string,
  definitionId:string,
  concurrencyToken:string,
){

  return deleteArtifactDefinition(
    organizationId,
    definitionId,
    concurrencyToken,
  )

}