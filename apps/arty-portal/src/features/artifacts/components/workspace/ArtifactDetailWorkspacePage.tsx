import ArrowBackRoundedIcon from "@mui/icons-material/ArrowBackRounded"
import DescriptionRoundedIcon from "@mui/icons-material/DescriptionRounded"
import OpenInNewRoundedIcon from "@mui/icons-material/OpenInNewRounded"

import {
 Alert,
 Box,
 Button,
 Card,
 CardContent,
 Chip,
 CircularProgress,
 Divider,
 Paper,
 Stack,
 Tab,
 Table,
 TableBody,
 TableCell,
 TableContainer,
 TableHead,
 TableRow,
 Tabs,
 Typography,
} from "@mui/material"

import {
 useEffect,
 useState,
} from "react"

import {
 useNavigate,
 useParams,
 useSearchParams,
} from "react-router-dom"

import {
 getOrganizationArtifact,
 type OrganizationArtifactDetail,
} from "../../../../services/api/organizationArtifacts"

import {
 useArtySession,
} from "../../../../auth/ArtySessionContext"

import {
 formatArtifactInventoryTimestamp,
} from "./ArtifactInventoryCardViewModel"

import {
 resolveArtifactWorkspaceTab,
 type ArtifactWorkspaceTab,
} from "../../models/artifactWorkspaceRouteModel"


function SummaryField({
 label,
 value,
}:{
 label:string
 value:string | number
}){

 return (

  <Stack
   spacing={0.4}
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


function DetailField({
 label,
 value,
}:{
 label:string
 value:string | number | null | undefined
}){

 return (

  <Stack spacing={0.45}>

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
     fontWeight:600,
     overflowWrap:"anywhere",
    }}
   >
    {
     value === null ||
     value === undefined ||
     value === ""
      ? "—"
      : value
    }
   </Typography>

  </Stack>

 )

}


export default function ArtifactDetailWorkspacePage(){

 const navigate =
  useNavigate()


 const {
  artifactId = "",
 } =
  useParams<{
   artifactId:string
  }>()


 const [
  searchParams,
  setSearchParams,
 ] =
  useSearchParams()


 const {
  context,
 } =
  useArtySession()


 const organizationId =
  context?.targetOrganizationId ??
  ""


 const [
  detail,
  setDetail,
 ] =
  useState<
   OrganizationArtifactDetail |
   null
  >(
   null,
  )


 const [
  loading,
  setLoading,
 ] =
  useState(true)


 const [
  error,
  setError,
 ] =
  useState<string | null>(
   null,
  )


 const activeTab =
  resolveArtifactWorkspaceTab(
   searchParams.get(
    "tab",
   ),
  )


 useEffect(
  () => {

   if(
    !organizationId ||
    !artifactId
   ){
    return
   }


   let active =
    true


   const load = async () => {

    setLoading(true)
    setError(null)


    try {

     const result =
      await getOrganizationArtifact(
       organizationId,
       artifactId,
      )


     if(active){
      setDetail(result)
     }

    }
    catch(caught){

     console.error(
      "Artifact detail workspace loading failed",
      caught,
     )


     if(active){
      setError(
       "Unable to load this Organization Artifact.",
      )
     }

    }
    finally {

     if(active){
      setLoading(false)
     }

    }

   }


   void load()


   return () => {
    active = false
   }

  },
  [
   artifactId,
   organizationId,
  ],
 )


 const setActiveTab = (
  tab:ArtifactWorkspaceTab,
 ) => {

  const next =
   new URLSearchParams(
    searchParams,
   )


  if(tab === "overview"){
   next.delete("tab")
  }
  else {
   next.set(
    "tab",
    tab,
   )
  }


  setSearchParams(
   next,
   {
    replace:true,
   },
  )

 }


 if(
  !organizationId ||
  !artifactId
 ){

  return (
   <Alert severity="warning">
    An active Organization and Artifact are required.
   </Alert>
  )

 }


 if(loading){

  return (

   <Box
    sx={{
     minHeight:280,
     display:"flex",
     alignItems:"center",
     justifyContent:"center",
    }}
   >
    <CircularProgress />
   </Box>

  )

 }


 if(error){

  return (
   <Alert severity="error">
    {error}
   </Alert>
  )

 }


 if(!detail){

  return (
   <Alert severity="warning">
    Organization Artifact data is unavailable.
   </Alert>
  )

 }


 const artifact =
  detail.artifact


 const activeAssessmentUses =
  detail.assessmentUses.filter(
   use =>
    use.isActive,
  )


 const lastUpdated =
  formatArtifactInventoryTimestamp(
   artifact.updatedAtUtc ??
   artifact.createdAtUtc,
  )


 return (

  <Stack spacing={3}>

   <Card variant="outlined">

    <CardContent
     sx={{
      p:{
       xs:2,
       md:2.5,
      },
      "&:last-child":{
       pb:{
        xs:2,
        md:2.5,
       },
      },
     }}
    >

     <Stack spacing={2.25}>

      <Stack
       direction={{
        xs:"column",
        md:"row",
       }}
       spacing={2}
       sx={{
        alignItems:{
         xs:"stretch",
         md:"center",
        },
        justifyContent:"space-between",
       }}
      >

       <Stack
        direction="row"
        spacing={1.5}
        sx={{
         alignItems:"center",
         minWidth:0,
        }}
       >

        <Box
         sx={{
          width:46,
          height:46,
          borderRadius:2,
          display:"flex",
          alignItems:"center",
          justifyContent:"center",
          bgcolor:"action.hover",
          color:"primary.main",
          flexShrink:0,
         }}
        >
         <DescriptionRoundedIcon />
        </Box>


        <Stack
         spacing={0.55}
         sx={{
          minWidth:0,
         }}
        >

         <Stack
          direction="row"
          spacing={1}
          sx={{
           alignItems:"center",
           flexWrap:"wrap",
          }}
         >

          <Typography
           variant="h5"
           sx={{
            fontWeight:750,
            lineHeight:1.2,
           }}
          >
           {artifact.name}
          </Typography>


          <Chip
           size="small"
           variant="outlined"
           label={
            artifact.status
           }
          />

         </Stack>


         <Typography
          variant="body2"
          color="text.secondary"
         >
          Organization Artifact
         </Typography>

        </Stack>

       </Stack>


       <Button
        variant="outlined"
        startIcon={
         <ArrowBackRoundedIcon />
        }
        onClick={
         () =>
          navigate(
           "/artifacts",
          )
        }
        sx={{
         minHeight:42,
         whiteSpace:"nowrap",
        }}
       >
        Back to Artifacts
       </Button>

      </Stack>


      <Divider />


      <Box
       sx={{
        display:"grid",
        gridTemplateColumns:{
         xs:"1fr",
         sm:"repeat(2,minmax(0,1fr))",
         lg:"repeat(4,minmax(0,1fr))",
        },
        gap:2.25,
       }}
      >

       <SummaryField
        label="Type"
        value={
         artifact.artifactType ||
         "Artifact"
        }
       />

       <SummaryField
        label="Framework"
        value="—"
       />

       <SummaryField
        label="Collection Type"
        value={
         artifact.collectionMethod ||
         "Manual"
        }
       />

       <SummaryField
        label="Last Updated"
        value={
         lastUpdated
        }
       />

      </Box>

     </Stack>

    </CardContent>

   </Card>


   <Box
    sx={{
     borderBottom:1,
     borderColor:"divider",
     bgcolor:"background.paper",
    }}
   >

    <Tabs
     value={
      activeTab
     }
     onChange={
      (
       _,
       value:ArtifactWorkspaceTab,
      ) =>
       setActiveTab(
        value,
       )
     }
     variant="scrollable"
     scrollButtons="auto"
     allowScrollButtonsMobile
     aria-label="Artifact workspace navigation"
    >

     <Tab
      value="overview"
      label="Overview"
     />

     <Tab
      value="assessments-using"
      label={
       `Assessments Using (${activeAssessmentUses.length})`
      }
     />

     <Tab
      value="details"
      label="Details"
     />

     <Tab
      value="versions"
      label="Versions"
     />

    </Tabs>

   </Box>


   {
    activeTab ===
     "overview" && (

     <Box
      sx={{
       display:"grid",
       gridTemplateColumns:{
        xs:"1fr",
        lg:"minmax(0,2fr) minmax(280px,1fr)",
       },
       gap:2,
      }}
     >

      <Card variant="outlined">

       <CardContent>

        <Stack spacing={1.2}>

         <Typography
          variant="subtitle1"
          sx={{
           fontWeight:750,
          }}
         >
          Description
         </Typography>


         <Typography
          variant="body2"
          color={
           artifact.description
            ? "text.primary"
            : "text.secondary"
          }
          sx={{
           lineHeight:1.65,
           whiteSpace:"pre-wrap",
          }}
         >
          {
           artifact.description ||
           "No description has been provided."
          }
         </Typography>

        </Stack>

       </CardContent>

      </Card>


      <Stack spacing={2}>

       <Card variant="outlined">

        <CardContent>

         <Stack spacing={0.5}>

          <Typography
           variant="h4"
           color="primary.main"
           sx={{
            fontWeight:750,
           }}
          >
           {activeAssessmentUses.length}
          </Typography>

          <Typography
           variant="body2"
           sx={{
            fontWeight:700,
           }}
          >
           Assessments Using
          </Typography>

          <Button
           size="small"
           onClick={
            () =>
             setActiveTab(
              "assessments-using",
             )
           }
           sx={{
            alignSelf:"flex-start",
           }}
          >
           View Assessments
          </Button>

         </Stack>

        </CardContent>

       </Card>


       <Card variant="outlined">

        <CardContent>

         <Stack spacing={0.5}>

          <Typography
           variant="h4"
           color="primary.main"
           sx={{
            fontWeight:750,
           }}
          >
           {artifact.versionCount}
          </Typography>

          <Typography
           variant="body2"
           sx={{
            fontWeight:700,
           }}
          >
           Versions
          </Typography>

          <Button
           size="small"
           onClick={
            () =>
             setActiveTab(
              "versions",
             )
           }
           sx={{
            alignSelf:"flex-start",
           }}
          >
           View Versions
          </Button>

         </Stack>

        </CardContent>

       </Card>

      </Stack>

     </Box>

    )
   }


   {
    activeTab ===
     "assessments-using" && (

     <Stack spacing={2}>

      <Card variant="outlined">

       <CardContent>

        <Typography
         variant="h4"
         color="primary.main"
         sx={{
          fontWeight:750,
         }}
        >
         {activeAssessmentUses.length}
        </Typography>

        <Typography
         variant="body2"
         sx={{
          fontWeight:700,
          mt:0.3,
         }}
        >
         Active Assessment Relationships
        </Typography>

       </CardContent>

      </Card>


      {
       detail.assessmentUses.length === 0
        ? (

           <Alert severity="info">
            This Artifact is not currently associated with an Assessment.
           </Alert>

          )
        : (

           <TableContainer
            component={Paper}
            variant="outlined"
           >

            <Table size="medium">

             <TableHead>

              <TableRow>

               <TableCell>
                Assessment
               </TableCell>

               <TableCell>
                Status
               </TableCell>

               <TableCell>
                Objective Links
               </TableCell>

               <TableCell>
                Linked
               </TableCell>

               <TableCell align="right">
                Action
               </TableCell>

              </TableRow>

             </TableHead>


             <TableBody>

              {
               detail.assessmentUses.map(
                use => (

                 <TableRow
                  key={
                   use.associationId
                  }
                  hover
                 >

                  <TableCell>

                   <Typography
                    variant="body2"
                    sx={{
                     fontWeight:700,
                    }}
                   >
                    {
                     `Assessment ${use.assessmentId.slice(
                      0,
                      8,
                     )}`
                    }
                   </Typography>

                  </TableCell>


                  <TableCell>

                   <Chip
                    size="small"
                    variant="outlined"
                    label={
                     use.isActive
                      ? "Active"
                      : "Inactive"
                    }
                   />

                  </TableCell>


                  <TableCell>
                   {
                    use.assessmentFrameworkNodeIds.length
                   }
                  </TableCell>


                  <TableCell>
                   {
                    formatArtifactInventoryTimestamp(
                     use.linkedAtUtc,
                    )
                   }
                  </TableCell>


                  <TableCell align="right">

                   <Button
                    size="small"
                    endIcon={
                     <OpenInNewRoundedIcon />
                    }
                    onClick={
                     () =>
                      navigate(
                       `/assessments/${use.assessmentId}`,
                      )
                    }
                   >
                    Go to Assessment
                   </Button>

                  </TableCell>

                 </TableRow>

                ),
               )
              }

             </TableBody>

            </Table>

           </TableContainer>

          )
      }

     </Stack>

    )
   }


   {
    activeTab ===
     "details" && (

     <Card variant="outlined">

      <CardContent>

       <Stack spacing={2.25}>

        <Typography
         variant="subtitle1"
         sx={{
          fontWeight:750,
         }}
        >
         Artifact Details
        </Typography>


        <Box
         sx={{
          display:"grid",
          gridTemplateColumns:{
           xs:"1fr",
           sm:"repeat(2,minmax(0,1fr))",
           lg:"repeat(3,minmax(0,1fr))",
          },
          gap:2.5,
         }}
        >

         <DetailField
          label="Name"
          value={
           artifact.name
          }
         />

         <DetailField
          label="Type"
          value={
           artifact.artifactType
          }
         />

         <DetailField
          label="Status"
          value={
           artifact.status
          }
         />

         <DetailField
          label="Collection Type"
          value={
           artifact.collectionMethod
          }
         />

         <DetailField
          label="Source Type"
          value={
           artifact.sourceType
          }
         />

         <DetailField
          label="Source System"
          value={
           artifact.sourceSystem
          }
         />

         <DetailField
          label="Ownership"
          value={
           artifact.ownershipKind
          }
         />

         <DetailField
          label="Access Classification"
          value={
           artifact.accessClassification
          }
         />

        </Box>

       </Stack>

      </CardContent>

     </Card>

    )
   }


   {
    activeTab ===
     "versions" && (

     <Box
      sx={{
       display:"grid",
       gridTemplateColumns:{
        xs:"1fr",
        md:"repeat(3,minmax(0,1fr))",
       },
       gap:2,
      }}
     >

      <Card variant="outlined">
       <CardContent>
        <DetailField
         label="Version Count"
         value={
          artifact.versionCount
         }
        />
       </CardContent>
      </Card>

      <Card variant="outlined">
       <CardContent>
        <DetailField
         label="Current Version"
         value={
          artifact.currentVersionId
         }
        />
       </CardContent>
      </Card>

      <Card variant="outlined">
       <CardContent>
        <DetailField
         label="Current Finalized Version"
         value={
          artifact.currentFinalizedVersionId
         }
        />
       </CardContent>
      </Card>

     </Box>

    )
   }

  </Stack>

 )

}