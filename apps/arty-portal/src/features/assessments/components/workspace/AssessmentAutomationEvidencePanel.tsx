import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


export default function AssessmentAutomationEvidencePanel() {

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
            Automated Evidence
          </Typography>


          <Typography variant="body2">
            Runner: Windows Collector
          </Typography>


          <Typography variant="body2">
            Job: Collect Firewall Rules
          </Typography>


          <Typography variant="body2">
            Status: Completed
          </Typography>


          <Typography variant="body2">
            Collected: 08/23/2026
          </Typography>


        </Stack>

      </CardContent>

    </Card>
  )
}
