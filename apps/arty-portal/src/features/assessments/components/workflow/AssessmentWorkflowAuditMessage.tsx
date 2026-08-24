import {
  Typography,
} from "@mui/material"

interface Props {
  message:string
}

export default function AssessmentWorkflowAuditMessage({
  message,
}:Props) {

  return (
    <Typography color="text.secondary">
      {message}
    </Typography>
  )
}
