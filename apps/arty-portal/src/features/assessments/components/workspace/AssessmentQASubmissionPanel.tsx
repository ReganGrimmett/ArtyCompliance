import {
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentQASubmissionPanel() {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={2}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            QA Review
          </Typography>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            Preparation package validation and QA submission workflow.
          </Typography>


          <Button
            variant="outlined"
          >
            Submit for QA
          </Button>


        </Stack>

      </CardContent>

    </Card>
  )
}
