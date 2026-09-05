import type {
 ArtifactInventoryItem,
} from "./ArtifactInventoryItemModel"

import {
 createArtifactInventoryCardView,
} from "./ArtifactInventoryCardViewModel"


export type ArtifactInventoryRow = {

 item:
  ArtifactInventoryItem

 name:string

 type:string

 framework:string

 controlMappings:string

 assessmentsUsing:number

 lastUpdated:string

 collectionType:string

 status:string

}


export function createArtifactInventoryRow(
 item:ArtifactInventoryItem,
):ArtifactInventoryRow {

 const view =
  createArtifactInventoryCardView(
   item,
  )


 return {

  item,

  name:
   view.name,

  type:
   view.type,

  framework:
   view.framework,

  controlMappings:
   view.controlMappings,

  assessmentsUsing:
   view.assessmentsUsing,

  lastUpdated:
   view.lastUpdated,

  collectionType:
   view.collectionType,

  status:
   view.status,

 }

}


export function createArtifactInventoryRows(
 items:ArtifactInventoryItem[],
){

 return items.map(
  createArtifactInventoryRow,
 )

}
