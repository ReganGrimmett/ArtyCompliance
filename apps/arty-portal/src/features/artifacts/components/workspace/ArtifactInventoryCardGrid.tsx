import {
 Box,
} from "@mui/material"

import type {
 ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"

import type {
 ArtifactWorkspaceTab,
} from "../../models/artifactWorkspaceRouteModel"

import ArtifactInventoryCard from "./ArtifactInventoryCard"

import type {
 ArtifactInventoryItem,
} from "./ArtifactInventoryItemModel"


type Props = {

 items:
  ArtifactInventoryItem[]

 density:
  "small" | "medium" | "large"

 onOpen?:
 (
  item:ArtifactInventoryItem
 )=>void

 onOpenTab?:
 (
  item:ArtifactInventoryItem,
  tab:ArtifactWorkspaceTab,
 )=>void

 onEdit?:
 (
  definition:ArtifactDefinitionRegistryState
 )=>void

 onDelete?:
 (
  definition:ArtifactDefinitionRegistryState
 )=>void

}


export default function ArtifactInventoryCardGrid(
 props:Props,
){

 const columns =
  props.density === "large"
   ? {
      xs:"minmax(0,1fr)",
     }
   :
  props.density === "small"
   ? {
      xs:"1fr",
      sm:"repeat(2,minmax(0,1fr))",
      lg:"repeat(3,minmax(0,1fr))",
      xl:"repeat(4,minmax(0,1fr))",
     }
   : {
      xs:"1fr",
      sm:"repeat(2,minmax(0,1fr))",
      xl:"repeat(3,minmax(0,1fr))",
     }


 return (

  <Box
   sx={{
    display:"grid",
    gridTemplateColumns:
     columns,
    gap:
     props.density === "small"
      ? 1.5
      : 2.5,
    alignItems:"stretch",
    width:"100%",
    "& > *":{
     minWidth:0,
     width:"100%",
    },
   }}
  >

   {
    props.items.map(
     item => (

      <ArtifactInventoryCard
       key={
        item.id
       }
       item={
        item
       }
       density={
        props.density
       }
       onOpen={
        props.onOpen
       }
       onOpenTab={
        props.onOpenTab
       }
       onEdit={
        props.onEdit
       }
       onDelete={
        props.onDelete
       }
      />

     ),
    )
   }

  </Box>

 )

}