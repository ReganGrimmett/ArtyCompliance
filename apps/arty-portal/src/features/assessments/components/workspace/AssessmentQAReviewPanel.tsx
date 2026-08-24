import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentQAReviewPanel() {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={1}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            QA Review
          </Typography>


          <Typography variant="body2">
            Reviewer: QA Analyst
          </Typography>


          <Typography variant="body2">
            Status: In Review
          </Typography>


          <Typography variant="body2">
            Comments: 3
          </Typography>


          <Typography variant="body2">
            Evidence Requests: 1
          </Typography>


        </Stack>

      </CardContent>

    </Card>
  )
}
