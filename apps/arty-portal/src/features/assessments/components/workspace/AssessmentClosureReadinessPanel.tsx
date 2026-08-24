import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


const checks = [
  {
    label: "Final Evidence Review",
    status: "Complete",
  },
  {
    label: "Findings Review",
    status: "Pending",
  },
  {
    label: "QA Approval",
    status: "Complete",
  },
]


export default function AssessmentClosureReadinessPanel() {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={2}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            Closure Readiness
          </Typography>


          {
            checks.map(check => (
              <Stack
                key={check.label}
                direction="row"
                sx={{
                  justifyContent: "space-between",
                }}
              >

                <Typography
                  variant="body2"
                >
                  {check.label}
                </Typography>


                <Chip
                  size="small"
                  label={check.status}
                />

              </Stack>
            ))
          }


          <Chip
            label="Not Ready"
          />

        </Stack>

      </CardContent>

    </Card>
  )
}
