import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentClosureSnapshotPanel() {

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
            Closure Snapshot
          </Typography>


          <Typography variant="body2">
            Snapshot ID: CLS-2026-00124
          </Typography>


          <Typography variant="body2">
            Final Score: 92%
          </Typography>


          <Typography variant="body2">
            Outcome: Met
          </Typography>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            Immutable historical record
          </Typography>


        </Stack>

      </CardContent>

    </Card>
  )
}
