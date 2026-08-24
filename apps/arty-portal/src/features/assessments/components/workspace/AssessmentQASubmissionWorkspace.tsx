import {
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentQASubmissionWorkspace() {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={2}>

          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
            }}
          >
            QA Submission
          </Typography>


          <Typography variant="body2">
            Preparation Package Readiness: 92%
          </Typography>


          <Typography variant="body2">
            Requirements Reviewed
          </Typography>


          <Typography variant="body2">
            Evidence Linked
          </Typography>


          <Typography variant="body2">
            SSP Updated
          </Typography>


          <Button
            variant="contained"
          >
            Send to QA
          </Button>


        </Stack>

      </CardContent>

    </Card>
  )
}
