import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentExecutionTimeline() {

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
            Assessment Timeline
          </Typography>

          <Typography variant="body2">
            Created
          </Typography>

          <Typography variant="body2">
            Preparation Started
          </Typography>

          <Typography variant="body2">
            Evidence Collection
          </Typography>

          <Typography variant="body2">
            QA Submitted
          </Typography>

          <Typography variant="body2">
            QA Approved
          </Typography>

          <Typography variant="body2">
            Closed
          </Typography>

        </Stack>

      </CardContent>
    </Card>
  )
}
