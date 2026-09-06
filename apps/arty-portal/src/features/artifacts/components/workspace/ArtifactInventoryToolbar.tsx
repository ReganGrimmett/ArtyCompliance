import BookmarkBorderRoundedIcon from "@mui/icons-material/BookmarkBorderRounded"
import CheckRoundedIcon from "@mui/icons-material/CheckRounded"
import FilterListRoundedIcon from "@mui/icons-material/FilterListRounded"
import SearchRoundedIcon from "@mui/icons-material/SearchRounded"
import TableRowsRoundedIcon from "@mui/icons-material/TableRowsRounded"
import ViewModuleRoundedIcon from "@mui/icons-material/ViewModuleRounded"

import {
 Box,
 Button,
 FormControlLabel,
 InputAdornment,
 ListItemIcon,
 ListItemText,
 Menu,
 MenuItem,
 Stack,
 Switch,
 TextField,
 ToggleButton,
 ToggleButtonGroup,
} from "@mui/material"

import {
 useState,
 type MouseEvent,
} from "react"

import type {
 ArtifactSavedView,
} from "./ArtifactInventorySavedViews"


export type ArtifactCardSize =
 "small" |
 "medium" |
 "large"


export type ArtifactViewMode =
 "card" |
 "table"


type ArtifactInventoryToolbarProps = {

 search:string

 onSearchChange:
 (value:string)=>void

 filtersOpen:boolean

 filterCount:number

 onToggleFilters:
 ()=>void

 savedViews:
 ArtifactSavedView[]

 activeSavedViewId?:string

 onApplySavedView:
  (view:ArtifactSavedView)=>void

 showArchived:boolean

 onShowArchivedChange:
  (value:boolean)=>void

 showArchivedDisabled?:boolean

 viewMode:
 ArtifactViewMode

 onViewModeChange:
 (value:ArtifactViewMode)=>void

 cardSize:
 ArtifactCardSize

 onCardSizeChange:
 (value:ArtifactCardSize)=>void

}


export default function ArtifactInventoryToolbar(
 props:ArtifactInventoryToolbarProps,
){

 const [
  savedViewAnchor,
  setSavedViewAnchor,
 ] = useState<HTMLElement | null>(
  null,
 )


 const handleSavedViewsOpen = (
  event:MouseEvent<HTMLElement>,
 ) => {

  setSavedViewAnchor(
   event.currentTarget,
  )

 }


 const handleSavedView = (
  view:ArtifactSavedView,
 ) => {

  props.onApplySavedView(
   view,
  )

  setSavedViewAnchor(
   null,
  )

 }


 return (

  <Stack
   direction={{
    xs:"column",
    lg:"row",
   }}
   spacing={1.25}
   sx={{
    alignItems:{
     xs:"stretch",
     lg:"center",
    },
   }}
  >

   <TextField
    size="small"
    placeholder="Search artifacts..."
    value={
     props.search
    }
    onChange={
     event =>
      props.onSearchChange(
       event.target.value,
      )
    }
    sx={{
     flexGrow:1,
     minWidth:0,
     "& .MuiOutlinedInput-root":{
      minHeight:46,
     },
    }}
    slotProps={{
     input:{
      startAdornment:(
       <InputAdornment position="start">

        <SearchRoundedIcon
         fontSize="small"
         color="action"
        />

       </InputAdornment>
      ),
     },
    }}
   />


   <Button
    variant="outlined"
    startIcon={
     <BookmarkBorderRoundedIcon />
    }
    onClick={
     handleSavedViewsOpen
    }
    aria-haspopup="menu"
    aria-expanded={
     savedViewAnchor !== null
      ? "true"
      : undefined
    }
    sx={{
     minHeight:46,
     px:2,
     whiteSpace:"nowrap",
    }}
   >
    Saved Views
   </Button>


   <Menu
    anchorEl={
     savedViewAnchor
    }
    open={
     savedViewAnchor !== null
    }
    onClose={
     () =>
      setSavedViewAnchor(
       null,
      )
    }
    slotProps={{
     paper:{
      sx:{
       minWidth:230,
      },
     },
    }}
   >

    {
     props.savedViews.map(
      view => {

       const selected =
        props.activeSavedViewId ===
        view.id


       return (

        <MenuItem
         key={
          view.id
         }
         selected={
          selected
         }
         onClick={
          () =>
           handleSavedView(
            view,
           )
         }
        >

         <ListItemIcon>

          {
           selected
            ? (
               <CheckRoundedIcon
                fontSize="small"
               />
              )
            : (
               <Box
                sx={{
                 width:20,
                }}
               />
              )
          }

         </ListItemIcon>

         <ListItemText
          primary={
           view.name
          }
         />

        </MenuItem>

       )

      },
     )
    }

   </Menu>


   <Button
    variant="outlined"
    startIcon={
     <FilterListRoundedIcon />
    }
    onClick={
     props.onToggleFilters
    }
    aria-expanded={
     props.filtersOpen
    }
    sx={{
     minHeight:46,
     px:2,
     whiteSpace:"nowrap",
     bgcolor:
      props.filtersOpen
       ? "action.selected"
       : "transparent",
    }}
   >
    {
     props.filterCount > 0
      ? `Filters (${props.filterCount})`
      : "Filters"
    }
   </Button>


   <FormControlLabel
    control={
     <Switch
      size="small"
      checked={
       props.showArchived
      }
      disabled={
       props.showArchivedDisabled
      }
      onChange={
       (_,checked) =>
        props.onShowArchivedChange(
         checked,
        )
      }
      slotProps={{
       input:{
        "aria-label":
         "Show Archived",
       },
      }}
     />
    }
    label="Show Archived"
    sx={{
     ml:{
      xs:0,
      lg:.25,
     },
     mr:0,
     whiteSpace:"nowrap",
    }}
   />

   <ToggleButtonGroup
    size="small"
    exclusive
    value={
     props.viewMode
    }
    onChange={
     (_,value) => {

      if(value){
       props.onViewModeChange(
        value,
       )
      }

     }
    }
    sx={{
     minHeight:46,
     "& .MuiToggleButton-root":{
      minHeight:46,
      px:2,
      gap:.75,
      textTransform:"none",
      fontWeight:650,
     },
    }}
   >

    <ToggleButton value="card">

     <ViewModuleRoundedIcon
      fontSize="small"
     />

     Cards

    </ToggleButton>


    <ToggleButton value="table">

     <TableRowsRoundedIcon
      fontSize="small"
     />

     Table

    </ToggleButton>

   </ToggleButtonGroup>


   <ToggleButtonGroup
    size="small"
    exclusive
    value={
     props.cardSize
    }
    disabled={
     props.viewMode !== "card"
    }
    onChange={
     (_,value) => {

      if(value){
       props.onCardSizeChange(
        value,
       )
      }

     }
    }
    sx={{
     minHeight:46,
     "& .MuiToggleButton-root":{
      minWidth:48,
      minHeight:46,
      px:1.5,
      textTransform:"none",
      fontWeight:700,
     },
    }}
   >

    <ToggleButton value="small">
     S
    </ToggleButton>

    <ToggleButton value="medium">
     M
    </ToggleButton>

    <ToggleButton value="large">
     L
    </ToggleButton>

   </ToggleButtonGroup>

  </Stack>

 )

}
