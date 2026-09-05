import type {
 ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"

import type {
 ArtifactInventoryFilterOptions,
 ArtifactUpdatedRange,
 OrganizationArtifactFilters,
} from "./ArtifactInventoryFilterModel"

import type {
 ArtifactInventoryItem,
} from "./ArtifactInventoryItemModel"


export type ArtifactInventoryCardView = {

 id:string

 name:string

 description:string

 type:string

 framework:string

 controlMappings:string

 assessmentsUsing:number

 collectionType:string

 lastUpdated:string

 lastUpdatedAt?:string

 status:string

 sourceType:string

 definition?:ArtifactDefinitionRegistryState

}


export function formatArtifactInventoryTimestamp(
 value:string | null | undefined,
){

 if(!value){
  return "Not available"
 }


 const date =
  new Date(value)


 if(
  Number.isNaN(
   date.getTime(),
  )
 ){
  return value
 }


 return new Intl.DateTimeFormat(
  undefined,
  {
   year:"numeric",
   month:"short",
   day:"numeric",
  },
 ).format(date)

}


export function createArtifactInventoryCardView(
 item:ArtifactInventoryItem,
):ArtifactInventoryCardView {

 if(
  item.kind === "definition"
 ){

  return {

   id:item.id,

   name:
    item.definition.key,

   description:
    "Governed artifact definition. Organization artifact metadata is not available yet.",

   type:
    "Not available",

   framework:
    "Not available",

   controlMappings:
    "Not available",

   assessmentsUsing:0,

   collectionType:
    "Not available",

   lastUpdated:
    "Not available",

   status:
    item.definition.status,

   sourceType:
    item.definition.sourceType,

   definition:
    item.definition,

  }

 }


 const artifact =
  item.artifact


 const updatedAt =
  artifact.updatedAtUtc ??
  artifact.createdAtUtc ??
  undefined


 return {

  id:item.id,

  name:
   artifact.name,

  description:
   artifact.description?.trim() ||
   "No description provided.",

  type:
   artifact.artifactType?.trim() ||
   "Artifact",

  framework:
    artifact.frameworkName?.trim() ||
    "Not mapped",

   controlMappings:
    String(
     artifact.objectiveMappingCount,
    ),

   assessmentsUsing:
    artifact.assessmentUseCount,

  collectionType:
   artifact.collectionMethod?.trim() ||
   "Not specified",

  lastUpdated:
   formatArtifactInventoryTimestamp(
    updatedAt,
   ),

  lastUpdatedAt:
   updatedAt,

  status:
   artifact.status,

  sourceType:
   artifact.sourceType,

  definition:
   item.definition,

 }

}


function distinctValues(
 values:string[],
){

 return [
  ...new Set(
   values.filter(
    value =>
     value.length > 0 &&
     value !== "Not available",
   ),
  ),
 ]
 .sort(
  (left,right) =>
   left.localeCompare(
    right,
   ),
 )

}


export function createArtifactInventoryFilterOptions(
 items:ArtifactInventoryItem[],
):ArtifactInventoryFilterOptions {

 const views =
  items.map(
   createArtifactInventoryCardView,
  )


 return {

  statuses:
   distinctValues(
    views.map(
     view =>
      view.status,
    ),
   ),

  artifactTypes:
   distinctValues(
    views.map(
     view =>
      view.type,
    ),
   ),

  frameworks:
    distinctValues(
     views.map(
      view =>
       view.framework,
     ),
    ),

  collectionTypes:
   distinctValues(
    views.map(
     view =>
      view.collectionType,
    ),
   ),

 }

}


function updatedRangeDays(
 range:ArtifactUpdatedRange,
){

 switch(range){

  case "7d":
   return 7

  case "30d":
   return 30

  case "90d":
   return 90

 }

}


function matchesUpdatedRange(
 value:string | undefined,
 range:ArtifactUpdatedRange,
){

 if(!value){
  return false
 }


 const timestamp =
  new Date(value).getTime()


 if(
  Number.isNaN(
   timestamp,
  )
 ){
  return false
 }


 const maximumAge =
  updatedRangeDays(
   range,
  ) *
  24 *
  60 *
  60 *
  1000


 return (
  Date.now() -
  timestamp
 ) <= maximumAge

}


export function filterArtifactInventoryItems(
 items:ArtifactInventoryItem[],
 filters:OrganizationArtifactFilters,
 search:string,
){

 const normalizedSearch =
  search
   .trim()
   .toLowerCase()


 return items
  .filter(
   item => {

    const view =
     createArtifactInventoryCardView(
      item,
     )


    if(
     normalizedSearch &&
     ![
      view.name,
      view.description,
      view.type,
       view.framework,
       view.status,
      view.sourceType,
      view.collectionType,
     ]
      .join(" ")
      .toLowerCase()
      .includes(
       normalizedSearch,
      )
    ){
     return false
    }


    if(
     filters.status &&
     view.status !==
      filters.status
    ){
     return false
    }


    if(
     filters.artifactType &&
     view.type !==
      filters.artifactType
    ){
     return false
    }


    if(
     filters.collectionType &&
     view.collectionType !==
      filters.collectionType
    ){
     return false
    }


    if(
     filters.assessmentsUsing ===
      "used" &&
     view.assessmentsUsing <= 0
    ){
     return false
    }


    if(
     filters.assessmentsUsing ===
      "unused" &&
     view.assessmentsUsing > 0
    ){
     return false
    }


    if(
     filters.updatedRange &&
     !matchesUpdatedRange(
      view.lastUpdatedAt,
      filters.updatedRange,
     )
    ){
     return false
    }


    return true

   },
  )
  .sort(
   (left,right) =>
    createArtifactInventoryCardView(
     left,
    )
    .name
    .localeCompare(
     createArtifactInventoryCardView(
      right,
     ).name,
    ),
  )

}
