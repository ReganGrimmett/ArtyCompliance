import AccountTreeRoundedIcon from "@mui/icons-material/AccountTreeRounded"
import DescriptionRoundedIcon from "@mui/icons-material/DescriptionRounded"
import TableChartRoundedIcon from "@mui/icons-material/TableChartRounded"

import {
 Box,
 ButtonBase,
 Card,
 CardContent,
 Chip,
 Divider,
 Stack,
 Typography,
} from "@mui/material"


import type {
 ArtifactWorkspaceTab,
} from "../../models/artifactWorkspaceRouteModel"

import ArtifactInventoryActions from "./ArtifactInventoryActions"

import {
 createArtifactInventoryCardView,
} from "./ArtifactInventoryCardViewModel"

import type {
 ArtifactInventoryItem,
} from "./ArtifactInventoryItemModel"


type Props = {
  item:
    ArtifactInventoryItem

  density:
    | 'small'
    | 'medium'
    | 'large'

  onOpen?:
    (item: ArtifactInventoryItem) => void

  onOpenTab?:
    (
      item: ArtifactInventoryItem,
      tab: ArtifactWorkspaceTab,
    ) => void

  onEdit?:
    (item: ArtifactInventoryItem) => void

  onDuplicate?:
    (item: ArtifactInventoryItem) => void

  onArchive?:
    (item: ArtifactInventoryItem) => void

  onRestore?:
    (item: ArtifactInventoryItem) => void

  onDelete?:
    (item: ArtifactInventoryItem) => void

  onRestoreDeleted?:
    (item: ArtifactInventoryItem) => void

  onSelect?:
    (item: ArtifactInventoryItem) => void
}


function ArtifactTypeIcon({
 artifactType,
}:{
 artifactType:string
}){

 const normalized =
  artifactType.toLowerCase()


 const icon =
  normalized.includes("inventory") ||
  normalized.includes("matrix") ||
  normalized.includes("spreadsheet") ||
  normalized.includes("export")
   ? (
      <TableChartRoundedIcon
       fontSize="small"
      />
     )
   :
  normalized.includes("diagram") ||
  normalized.includes("architecture") ||
  normalized.includes("network")
   ? (
      <AccountTreeRoundedIcon
       fontSize="small"
      />
     )
   : (
      <DescriptionRoundedIcon
       fontSize="small"
      />
     )


 return (

  <Box
   sx={{
    width:42,
    height:42,
    borderRadius:2,
    display:"flex",
    alignItems:"center",
    justifyContent:"center",
    bgcolor:"action.hover",
    color:"primary.main",
    flexShrink:0,
   }}
  >
   {icon}
  </Box>

 )

}


function Metadata({
 label,
 value,
 emphasis = false,
}:{
 label:string
 value:string | number
 emphasis?:boolean
}){

 return (

  <Stack
   spacing={0.35}
   sx={{
    minWidth:0,
   }}
  >

   <Typography
    variant="caption"
    color="text.secondary"
    sx={{
     fontWeight:700,
    }}
   >
    {label}
   </Typography>


   <Typography
    variant="body2"
    sx={{
     fontWeight:650,
     color:
      emphasis
       ? "primary.main"
       : "text.primary",
     overflow:"hidden",
     textOverflow:"ellipsis",
     whiteSpace:"nowrap",
    }}
    title={
     String(value)
    }
   >
    {value}
   </Typography>

  </Stack>

 )

}


export default function ArtifactInventoryCard(
 props:Props,
){
  const view =
    createArtifactInventoryCardView(
      props.item,
    )

  const artifact =
    props.item.kind ===
      'organizationArtifact'
      ? props.item.artifact
      : null

  const displayStatus =
    artifact?.isDeleted
      ? 'Deleted'
      : artifact?.isArchived
        ? 'Archived'
        : view.status

  const openArtifact =
    artifact &&
    !artifact.isDeleted &&
    props.onOpen
      ? () =>
          props.onOpen?.(
            props.item,
          )
      : undefined

  const openAssessments =
    artifact &&
    !artifact.isDeleted &&
    props.onOpenTab
      ? () =>
          props.onOpenTab?.(
            props.item,
            'assessments-using',
          )
      : undefined

  const editArtifact =
    artifact &&
    !artifact.isArchived &&
    !artifact.isDeleted &&
    props.onEdit
      ? () =>
          props.onEdit?.(
            props.item,
          )
      : undefined

  const duplicateArtifact =
    artifact &&
    !artifact.isDeleted &&
    props.onDuplicate
      ? () =>
          props.onDuplicate?.(
            props.item,
          )
      : undefined

  const archiveArtifact =
    artifact &&
    !artifact.isArchived &&
    !artifact.isDeleted &&
    props.onArchive
      ? () =>
          props.onArchive?.(
            props.item,
          )
      : undefined

  const restoreArtifact =
    artifact?.isArchived &&
    !artifact.isDeleted &&
    props.onRestore
      ? () =>
          props.onRestore?.(
            props.item,
          )
      : undefined

  const deleteArtifact =
    artifact &&
    !artifact.isDeleted &&
    props.onDelete
      ? () =>
          props.onDelete?.(
            props.item,
          )
      : undefined

  const restoreDeletedArtifact =
    artifact?.isDeleted &&
    props.onRestoreDeleted
      ? () =>
          props.onRestoreDeleted?.(
            props.item,
          )
      : undefined



 const activateCard = () => {

  openArtifact?.()

 }


 const handleKeyDown = (
  event:React.KeyboardEvent,
 ) => {

  if(
   !openArtifact ||
   (
    event.key !== "Enter" &&
    event.key !== " "
   )
  ){
   return
  }


  event.preventDefault()

  activateCard()

 }


 const large =
  props.density === "large"

 const small =
  props.density === "small"


 return (

  <Card
   variant="outlined"
   onClick={
    openArtifact
     ? activateCard
     : undefined
   }
   onKeyDown={
    handleKeyDown
   }
   role={
    openArtifact
     ? "button"
     : undefined
   }
   tabIndex={
    openArtifact
     ? 0
     : undefined
   }
   sx={{
    width:"100%",
    height:"100%",
    minWidth:0,
    cursor:
     openArtifact
      ? "pointer"
      : "default",
    transition:
     "box-shadow .18s ease, border-color .18s ease",
    "&:hover":{
     boxShadow:
      openArtifact
       ? 2
       : undefined,
    },
   }}
  >

   <CardContent
    sx={{
     p:
      small
       ? 1.6
       : 2.25,
     "&:last-child":{
      pb:
       small
        ? 1.6
        : 2.25,
     },
    }}
   >

    <Stack spacing={2}>

     <Stack
      direction="row"
      spacing={1.35}
      sx={{
       alignItems:"flex-start",
       minWidth:0,
      }}
     >

      <ArtifactTypeIcon
       artifactType={
        view.type
       }
      />


      <Box
       sx={{
        minWidth:0,
        flex:1,
       }}
      >

       {
        openArtifact
         ? (

            <ButtonBase
             onClick={
              event => {

               event.stopPropagation()

               openArtifact()

              }
             }
             sx={{
              display:"block",
              maxWidth:"100%",
              textAlign:"left",
              borderRadius:0.5,
             }}
            >

             <Typography
              variant={
               large
                ? "h5"
                :
               small
                ? "subtitle1"
                : "h6"
              }
              sx={{
               fontWeight:750,
               lineHeight:1.25,
               color:"primary.main",
               overflow:"hidden",
               textOverflow:"ellipsis",
               whiteSpace:"nowrap",
               "&:hover":{
                textDecoration:"underline",
               },
              }}
              title={
               view.name
              }
             >
              {view.name}
             </Typography>

            </ButtonBase>

           )
         : (

            <Typography
             variant={
              large
               ? "h5"
               :
              small
               ? "subtitle1"
               : "h6"
             }
             sx={{
              fontWeight:750,
              lineHeight:1.25,
             }}
            >
             {view.name}
            </Typography>

           )
       }


       {
        !small && (

         <Typography
          variant="body2"
          color="text.secondary"
          sx={{
           mt:0.6,
           lineHeight:1.55,
           display:"-webkit-box",
           WebkitLineClamp:
            large
             ? 3
             : 2,
           WebkitBoxOrient:"vertical",
           overflow:"hidden",
          }}
         >
          {view.description}
         </Typography>

        )
       }

      </Box>


            {
       displayStatus === "Archived" && (

        <Chip
         size="small"
         variant="outlined"
         label="Archived"
        />

       )
      }

<ArtifactInventoryActions
       onOpen={
        openArtifact
       }
       onEdit={
        editArtifact
       }
        onDuplicate={
         duplicateArtifact
        }
       onArchive={
        archiveArtifact
       }
       onRestore={
        restoreArtifact
       }
       onDelete={
        deleteArtifact
       }
       onRestoreDeleted={
        restoreDeletedArtifact
       }
      />

     </Stack>


     <Divider />


     <Box
      sx={{
       display:"grid",
       gridTemplateColumns:
        large
         ? {
            xs:"repeat(2,minmax(0,1fr))",
            md:"repeat(3,minmax(0,1fr))",
            xl:"repeat(6,minmax(0,1fr))",
           }
         : {
            xs:"repeat(2,minmax(0,1fr))",
           },
       gap:
        large
         ? 2.25
         : 1.5,
      }}
     >

      <Metadata
       label="Type"
       value={
        view.type
       }
      />

      <Metadata
       label="Framework"
       value={
        view.framework
       }
      />

      <Metadata
       label="Objective Mappings"
       value={
        view.controlMappings
       }
      />


      <Box
       onClick={
        openAssessments
         ? event => {

            event.stopPropagation()

            openAssessments()

           }
         : undefined
       }
       sx={{
        cursor:
         openAssessments
          ? "pointer"
          : "default",
        minWidth:0,
        "&:hover .MuiTypography-root":{
         textDecoration:
          openAssessments
           ? "underline"
           : "none",
        },
       }}
      >

       <Metadata
        label="Assessments Using"
        value={
         view.assessmentsUsing
        }
        emphasis
       />

      </Box>


      <Metadata
       label="Collection Type"
       value={
        view.collectionType
       }
      />

      <Metadata
       label="Last Updated"
       value={
        view.lastUpdated
       }
       emphasis
      />

     </Box>


     {
      !large && (

       <Stack
        direction="row"
        spacing={1}
        sx={{
         flexWrap:"wrap",
        }}
       >

        <Chip
         size="small"
         variant="outlined"
         label={displayStatus}
        />

        {
         view.type !==
          "Not available" && (

          <Chip
           size="small"
           variant="outlined"
           label={
            view.type
           }
          />

         )
        }

       </Stack>

      )
     }

    </Stack>

   </CardContent>

  </Card>

 )

}
