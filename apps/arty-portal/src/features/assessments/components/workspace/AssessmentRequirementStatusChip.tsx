import {
  Chip,
} from "@mui/material"


interface Props {
  status: string
}


export default function AssessmentRequirementStatusChip({
  status,
}: Props) {

  return (
    <Chip
      size="small"
      label={status}
    />
  )
}
