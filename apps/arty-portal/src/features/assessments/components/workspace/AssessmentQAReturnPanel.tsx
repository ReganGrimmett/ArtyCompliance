import {
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentQAReturnPanel() {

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
            QA Return Loop
          </Typography>


          <Typography variant="body2">
            Reason: Missing implementation statement
          </Typography>


          <Button
            variant="outlined"
          >
            Return to Preparation
          </Button>


        </Stack>

      </CardContent>

    </Card>
  )
}
