import {
  Card,
  Typography,
} from "@mui/material"

export default function AssessmentResourceWorkload() {

  return (
    <Card sx={{p:2}}>
      <Typography
  sx={{
    fontWeight: 700,
  }}
>
        Resource Workload
      </Typography>

      <Typography color="text.secondary">
        Provider and assessor workload distribution.
      </Typography>
    </Card>
  )
}
