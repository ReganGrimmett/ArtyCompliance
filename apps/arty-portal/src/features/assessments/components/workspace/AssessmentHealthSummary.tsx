import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentHealthSummary() {

  return (
    <Card
      variant="outlined"
    >
      <CardContent>

        <Stack spacing={1}>

          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
            }}
          >
            Assessment Health
          </Typography>

          <Typography variant="body2">
            Evidence Health: Good
          </Typography>

          <Typography variant="body2">
            Documentation: Needs Review
          </Typography>

          <Typography variant="body2">
            Open Findings: 4
          </Typography>

          <Typography variant="body2">
            Tasks: 12
          </Typography>

          <Typography variant="body2">
            Risk: Medium
          </Typography>

        </Stack>

      </CardContent>
    </Card>
  )
}
