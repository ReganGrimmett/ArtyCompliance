import {
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Button,
  Typography,
} from "@mui/material"


type Props = {

  open:boolean

  mode:"retire"|"delete"

  onCancel:()=>void

  onConfirm:()=>void

}


export default function ArtifactLifecycleConfirmationDialog(
  props:Props,
){

  const retire =
    props.mode === "retire"


  return (

    <Dialog
      open={props.open}
      onClose={props.onCancel}
    >

      <DialogTitle>
        {
          retire
            ? "Retire Artifact Definition"
            : "Delete Artifact Definition"
        }
      </DialogTitle>


      <DialogContent>

        <Typography>

          {
            retire
              ? "This will move the artifact definition into the retired lifecycle state."
              : "Artifact definition deletion is not available until a governed deletion contract is implemented."
          }

        </Typography>

      </DialogContent>


      <DialogActions>

        <Button
          onClick={props.onCancel}
        >
          Cancel
        </Button>


        <Button
          variant="contained"
          color={
            retire
              ? "primary"
              : "error"
          }
          onClick={props.onConfirm}
        >
          {
            retire
              ? "Confirm Retire"
              : "Close"
          }
        </Button>

      </DialogActions>


    </Dialog>

  )

}
