import {
  Card,
  Typography,
} from "@mui/material"

export default function AssessmentTimelineMetrics() {

  return (
    <Card sx={{p:2}}>
      <Typography
  sx={{
    fontWeight: 700,
  }}
>
        Timeline Health
      </Typography>

      <Typography color="text.secondary">
        Milestones, deadlines, and assessment aging.
      </Typography>
    </Card>
  )
}
