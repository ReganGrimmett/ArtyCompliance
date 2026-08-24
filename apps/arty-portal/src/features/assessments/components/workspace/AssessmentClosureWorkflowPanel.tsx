import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentClosureWorkflowPanel() {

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
            Assessment Closure Readiness
          </Typography>

          <Typography variant="body2">
            Requirements finalized
          </Typography>

          <Typography variant="body2">
            Evidence finalized
          </Typography>

          <Typography variant="body2">
            QA approved
          </Typography>

          <Typography variant="body2">
            SSP finalized
          </Typography>

          <Typography variant="body2">
            Status: Ready for Closure
          </Typography>

        </Stack>

      </CardContent>
    </Card>
  )
}
