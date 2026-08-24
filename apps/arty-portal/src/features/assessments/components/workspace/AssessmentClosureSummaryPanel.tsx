import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentClosureSummaryPanel() {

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
            Closure Summary
          </Typography>

          <Typography variant="body2">
            Final determination summary available.
          </Typography>

          <Typography variant="body2">
            Assessment outcome preserved.
          </Typography>

        </Stack>

      </CardContent>
    </Card>
  )
}
