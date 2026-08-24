import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentFindingCard() {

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
            Missing MFA Enforcement
          </Typography>

          <Typography variant="body2">
            Requirement: AC.L2-3.5.3
          </Typography>

          <Chip
            size="small"
            label="High Severity"
          />

          <Chip
            size="small"
            label="Open"
          />

        </Stack>

      </CardContent>
    </Card>
  )
}
