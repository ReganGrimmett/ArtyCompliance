import {
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentClosureConfirmationPanel() {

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
            Close Assessment
          </Typography>

          <Typography variant="body2">
            Final Score: 92%
          </Typography>

          <Typography variant="body2">
            Outcome: Met
          </Typography>

          <Typography variant="body2">
            This action creates an immutable historical snapshot.
          </Typography>

          <Button
            variant="contained"
          >
            Confirm Closure
          </Button>

        </Stack>

      </CardContent>
    </Card>
  )
}
