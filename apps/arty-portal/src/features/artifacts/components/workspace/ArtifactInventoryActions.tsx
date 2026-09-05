import {
 IconButton,
 ListItemIcon,
 ListItemText,
 Menu,
 MenuItem,
 Tooltip,
} from "@mui/material"

import DeleteOutlineRoundedIcon from "@mui/icons-material/DeleteOutlineRounded"
import EditOutlinedIcon from "@mui/icons-material/EditOutlined"
import MoreHorizRoundedIcon from "@mui/icons-material/MoreHorizRounded"
import OpenInNewRoundedIcon from "@mui/icons-material/OpenInNewRounded"

import {
 useState,
 type MouseEvent,
} from "react"


type Props = {

 onOpen?:()=>void

 onEdit?:()=>void

 onDelete?:()=>void

}


export default function ArtifactInventoryActions(
 props:Props,
){

 const [
  anchorEl,
  setAnchorEl,
 ] = useState<HTMLElement | null>(null)


 const open =
  Boolean(anchorEl)


 const handleOpenMenu = (
  event:MouseEvent<HTMLElement>,
 ) => {

  event.stopPropagation()

  setAnchorEl(
   event.currentTarget,
  )

 }




 const invoke = (
  event:MouseEvent<HTMLElement>,
  action?:()=>void,
 ) => {

  event.stopPropagation()

  setAnchorEl(null)

  action?.()

 }


 return (
  <>

   <Tooltip title="Artifact actions">

    <IconButton
     size="small"
     aria-label="Artifact actions"
     aria-haspopup="menu"
     aria-expanded={
      open
       ? "true"
       : undefined
     }
     onClick={
      handleOpenMenu
     }
    >

     <MoreHorizRoundedIcon
      fontSize="small"
     />

    </IconButton>

   </Tooltip>


   <Menu
    anchorEl={
     anchorEl
    }
    open={
     open
    }
    onClose={
     () =>
      setAnchorEl(null)
    }
   >

    <MenuItem
     disabled={
      !props.onOpen
     }
     onClick={
      event =>
       invoke(
        event,
        props.onOpen,
       )
     }
    >

     <ListItemIcon>
      <OpenInNewRoundedIcon
       fontSize="small"
      />
     </ListItemIcon>

     <ListItemText>
      Open
     </ListItemText>

    </MenuItem>


    <MenuItem
     disabled={
      !props.onEdit
     }
     onClick={
      event =>
       invoke(
        event,
        props.onEdit,
       )
     }
    >

     <ListItemIcon>
      <EditOutlinedIcon
       fontSize="small"
      />
     </ListItemIcon>

     <ListItemText>
      Edit
     </ListItemText>

    </MenuItem>


    <MenuItem
     disabled={
      !props.onDelete
     }
     onClick={
      event =>
       invoke(
        event,
        props.onDelete,
       )
     }
     sx={{
      color:
       props.onDelete
        ? "error.main"
        : undefined,
     }}
    >

     <ListItemIcon
      sx={{
       color:
        props.onDelete
         ? "error.main"
         : undefined,
      }}
     >
      <DeleteOutlineRoundedIcon
       fontSize="small"
      />
     </ListItemIcon>

     <ListItemText>
       Remove
      </ListItemText>

    </MenuItem>

   </Menu>

  </>
 )

}
