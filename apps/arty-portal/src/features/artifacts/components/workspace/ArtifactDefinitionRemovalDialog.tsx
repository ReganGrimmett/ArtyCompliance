import {
 Alert,
 Button,
 CircularProgress,
 Dialog,
 DialogActions,
 DialogContent,
 DialogContentText,
 DialogTitle,
 Stack,
 Typography,
} from "@mui/material"

import type {
 ArtifactDefinitionRegistryState,
 ArtifactDefinitionRemovalPlan,
} from "../../../../services/api/artifactDefinitions"


type Props = {

 open:boolean

 definition:
  ArtifactDefinitionRegistryState |
  null

 plan:
  ArtifactDefinitionRemovalPlan |
  null

 loading:boolean

 busy:boolean

 error:string | null

 onCancel:()=>void

 onConfirm:()=>void

}


export default function ArtifactDefinitionRemovalDialog(
 props:Props,
){

 const action =
  props.plan?.action


 const title =
  props.loading
   ? "Check Artifact Definition"
   : action === "Delete"
    ? "Delete Artifact Definition"
    : action === "Retire"
     ? "Retire Artifact Definition"
     : "Remove Artifact Definition"


 const confirmLabel =
  action === "Delete"
   ? "Delete"
   : action === "Retire"
    ? "Retire"
    : "Unavailable"


 const confirmDisabled =
  props.loading ||
  props.busy ||
  !props.plan ||
  action === "None"


 return (

  <Dialog
   open={props.open}
   onClose={
    props.busy
     ? undefined
     : props.onCancel
   }
   fullWidth
   maxWidth="sm"
  >

   <DialogTitle>
    {title}
   </DialogTitle>


   <DialogContent>

    <Stack spacing={2}>

     {
      props.loading && (

       <Stack
        direction="row"
        spacing={1.5}
        sx={{
         alignItems:"center",
        }}
       >

        <CircularProgress size={20} />

        <Typography>
         Checking publication and historical usage...
        </Typography>

       </Stack>

      )
     }


     {
      props.definition && (

       <DialogContentText>

        Artifact:
        {" "}
        <strong>
         {props.definition.key}
        </strong>

       </DialogContentText>

      )
     }


     {
      props.error && (

       <Alert severity="error">
        {props.error}
       </Alert>

      )
     }


     {
      action === "Delete" && (

       <Alert
        severity="warning"
        variant="outlined"
       >
        This definition has never been published and has no
        historical or operational references. Deleting it
        permanently removes the unused draft definition.
        The attributed audit trail is retained.
       </Alert>

      )
     }


     {
      action === "Retire" && (

       <Alert
        severity="info"
        variant="outlined"
       >
        This definition has published history or persisted
        references and cannot be physically deleted.
        Retirement preserves immutable historical truth and
        prevents the definition from being used for new work.
       </Alert>

      )
     }


     {
      action === "None" && (

       <Alert
        severity="info"
        variant="outlined"
       >
        {props.plan?.reason}
       </Alert>

      )
     }


     {
      props.plan &&
      action !== "None" && (

       <DialogContentText>
        {props.plan.reason}
       </DialogContentText>

      )
     }

    </Stack>

   </DialogContent>


   <DialogActions>

    <Button
     onClick={props.onCancel}
     disabled={props.busy}
    >
     Cancel
    </Button>


    <Button
     variant="contained"
     color="error"
     disabled={confirmDisabled}
     onClick={props.onConfirm}
     startIcon={
      props.busy
       ? <CircularProgress size={16} />
       : undefined
     }
    >
     {
      props.busy
       ? "Applying..."
       : confirmLabel
     }
    </Button>

   </DialogActions>

  </Dialog>

 )

}