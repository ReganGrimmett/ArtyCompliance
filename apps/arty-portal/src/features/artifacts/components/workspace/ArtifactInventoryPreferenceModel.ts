import type {
 ArtifactCardSize,
 ArtifactViewMode,
} from "./ArtifactInventoryToolbar"


export type ArtifactInventoryPresentationPreference = {

 viewMode:ArtifactViewMode

 cardSize:ArtifactCardSize

}


export const artifactInventoryPresentationStorageKey =
 "arty.artifacts.inventory.presentation.v1"


export const defaultArtifactInventoryPresentationPreference:
ArtifactInventoryPresentationPreference = {

 viewMode:"card",

 cardSize:"medium",

}


export function normalizeArtifactInventoryPresentationPreference(
 value:unknown,
):ArtifactInventoryPresentationPreference {

 if(
  !value ||
  typeof value !==
   "object"
 ){
  return {
   ...defaultArtifactInventoryPresentationPreference,
  }
 }


 const candidate =
  value as {
   viewMode?:unknown
   cardSize?:unknown
  }


 const viewMode =
  candidate.viewMode ===
   "table" ||
  candidate.viewMode ===
   "card"
   ? candidate.viewMode
   : defaultArtifactInventoryPresentationPreference
      .viewMode


 const cardSize =
  candidate.cardSize ===
   "small" ||
  candidate.cardSize ===
   "medium" ||
  candidate.cardSize ===
   "large"
   ? candidate.cardSize
   : defaultArtifactInventoryPresentationPreference
      .cardSize


 return {
  viewMode,
  cardSize,
 }

}


export function readArtifactInventoryPresentationPreference():
ArtifactInventoryPresentationPreference {

 if(
  typeof window ===
  "undefined"
 ){
  return {
   ...defaultArtifactInventoryPresentationPreference,
  }
 }


 try {

  const serialized =
   window.localStorage.getItem(
    artifactInventoryPresentationStorageKey,
   )


  if(!serialized){
   return {
    ...defaultArtifactInventoryPresentationPreference,
   }
  }


  return normalizeArtifactInventoryPresentationPreference(
   JSON.parse(
    serialized,
   ),
  )

 }
 catch {

  return {
   ...defaultArtifactInventoryPresentationPreference,
  }

 }

}


export function writeArtifactInventoryPresentationPreference(
 value:ArtifactInventoryPresentationPreference,
){

 if(
  typeof window ===
  "undefined"
 ){
  return
 }


 try {

  window.localStorage.setItem(
   artifactInventoryPresentationStorageKey,
   JSON.stringify(
    value,
   ),
  )

 }
 catch {

  /*
   * Browser storage availability is optional.
   * Presentation preference failure never blocks
   * Artifact workspace operation.
   */

 }

}