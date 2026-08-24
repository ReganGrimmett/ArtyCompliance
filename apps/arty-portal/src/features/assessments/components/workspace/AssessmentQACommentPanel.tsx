import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentQACommentPanel() {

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
            QA Comments
          </Typography>


          <Typography variant="body2">
            Missing implementation statement review requested.
          </Typography>


          <Typography variant="body2">
            Evidence validation requires additional context.
          </Typography>


        </Stack>

      </CardContent>

    </Card>
  )
}
