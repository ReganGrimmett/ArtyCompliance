import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentPOAMPanel() {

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
            POA&M Tracking
          </Typography>

          <Typography variant="body2">
            Milestone: MFA deployment complete
          </Typography>

          <Typography variant="body2">
            Owner: Security Team
          </Typography>

          <Typography variant="body2">
            Validation: Pending
          </Typography>

        </Stack>

      </CardContent>

    </Card>
  )
}
