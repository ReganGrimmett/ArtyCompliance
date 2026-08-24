import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


const events = [
  "Preparation Started",
  "Submitted for QA",
  "QA Approved",
  "Execution Started",
]


export default function AssessmentHistoryPanel() {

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
            Assessment History
          </Typography>


          {
            events.map(event => (
              <Typography
                key={event}
                variant="body2"
              >
                {event}
              </Typography>
            ))
          }


        </Stack>

      </CardContent>

    </Card>
  )
}
