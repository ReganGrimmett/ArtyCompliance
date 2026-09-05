import {
 Stack,
 TablePagination,
 Typography,
} from "@mui/material"

import type {
 ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"

import ArtifactInventoryCardGrid from "./ArtifactInventoryCardGrid"

import type {
 ArtifactInventoryItem,
} from "./ArtifactInventoryItemModel"

import type {
 ArtifactInventorySort,
} from "./ArtifactInventoryFilterModel"

import ArtifactInventoryTable from "./ArtifactInventoryTable"

import type {
 ArtifactWorkspaceTab,
} from "../../models/artifactWorkspaceRouteModel"


type Props = {

 items:
  ArtifactInventoryItem[]

 viewMode:
  "table" | "card"

 density:
  "small" | "medium" | "large"

 sort:
  ArtifactInventorySort

 onSortChange:
  (value:ArtifactInventorySort)=>void

 totalCount:number

 page:number

 pageSize:number

 onPageChange:
  (page:number)=>void

 onPageSizeChange:
  (pageSize:number)=>void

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

 onSelect?:
  (
   item:ArtifactInventoryItem
  )=>void

}


export default function ArtifactDefinitionInventory(
 props:Props,
){

 if(
  props.items.length === 0
 ){
  return (

   <Typography
    color="text.secondary"
   >
    No organization artifacts found.
   </Typography>

  )
 }


 return (

  <Stack spacing={1.5}>

   {
    props.viewMode ===
     "table"
     ? (

       <ArtifactInventoryTable
        items={
         props.items
        }
        sort={
         props.sort
        }
        onSortChange={
         props.onSortChange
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
        onSelect={
         props.onSelect
        }
       />

      )
     : (

       <ArtifactInventoryCardGrid
        items={
         props.items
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

      )
   }


   <TablePagination
    component="div"
    count={
     props.totalCount
    }
    page={
     props.page
    }
    rowsPerPage={
     props.pageSize
    }
    rowsPerPageOptions={[
     10,
     25,
     50,
     100,
    ]}
    onPageChange={
     (_,page) =>
      props.onPageChange(
       page,
      )
    }
    onRowsPerPageChange={
     event =>
      props.onPageSizeChange(
       Number(
        event.target.value,
       ),
      )
    }
    labelRowsPerPage="Artifacts per page"
   />

  </Stack>

 )

}