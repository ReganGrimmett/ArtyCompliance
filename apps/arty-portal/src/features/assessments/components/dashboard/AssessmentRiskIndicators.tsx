import {
  Card,
  Typography,
} from "@mui/material"

export default function AssessmentRiskIndicators() {

  return (
    <Card sx={{p:2}}>
      <Typography
  sx={{
    fontWeight: 700,
  }}
>
        Risk Indicators
      </Typography>

      <Typography color="text.secondary">
        Overdue, blocked, evidence, and finding risks.
      </Typography>
    </Card>
  )
}
