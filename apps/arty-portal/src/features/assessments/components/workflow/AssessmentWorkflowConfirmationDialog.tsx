import {
  Dialog,
  DialogTitle,
} from "@mui/material"

interface Props {
  open:boolean
}

export default function AssessmentWorkflowConfirmationDialog({
  open,
}:Props) {

  return (
    <Dialog open={open}>
      <DialogTitle>
        Confirm Assessment Action
      </DialogTitle>
    </Dialog>
  )
}
