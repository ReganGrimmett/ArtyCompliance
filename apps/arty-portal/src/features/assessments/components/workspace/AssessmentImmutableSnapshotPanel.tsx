import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentImmutableSnapshotPanel() {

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
            Assessment Closure Snapshot
          </Typography>

          <Typography variant="body2">
            Captured: 08/23/2026
          </Typography>

          <Typography variant="body2">
            Includes final score
          </Typography>

          <Typography variant="body2">
            Includes assessment outcome
          </Typography>

          <Typography variant="body2">
            Includes requirement states
          </Typography>

          <Typography variant="body2">
            Includes evidence references
          </Typography>

          <Typography variant="body2">
            Includes SSP version history
          </Typography>

        </Stack>

      </CardContent>
    </Card>
  )
}
