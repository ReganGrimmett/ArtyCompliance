import {
  Card,
  Stack,
  Typography,
} from "@mui/material"

export default function AssessmentPortfolioMetrics() {

  const metrics = [
    "Total Assessments",
    "Active Assessments",
    "Preparation",
    "QA Review",
    "Execution",
    "Closed",
  ]

  return (
    <Stack
      direction="row"
      spacing={2}
      sx={{ flexWrap: "wrap" }}
    >

      {
        metrics.map(
          metric => (
            <Card
              key={metric}
              sx={{
                p: 2,
                minWidth: 180,
              }}
            >
              <Typography variant="subtitle2">
                {metric}
              </Typography>
            </Card>
          ),
        )
      }

    </Stack>
  )
}
