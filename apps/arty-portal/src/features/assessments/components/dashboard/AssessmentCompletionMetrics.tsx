import {
  Card,
  Typography,
} from "@mui/material"

export default function AssessmentCompletionMetrics() {

  return (
    <Card sx={{p:2}}>
      <Typography
  sx={{
    fontWeight: 700,
  }}
>
        Completion Metrics
      </Typography>

      <Typography color="text.secondary">
        Requirements, evidence, documentation, and SSP completion.
      </Typography>
    </Card>
  )
}
